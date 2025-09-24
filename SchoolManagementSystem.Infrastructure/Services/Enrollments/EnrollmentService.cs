using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Enrollments;

namespace SchoolManagementSystem.Infrastructure.Services.Enrollments
{
    public sealed class EnrollmentService : IEnrollmentService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<EnrollmentService> _logger;
        private readonly IUserContext _user;

        public EnrollmentService(SchoolDbContext db, ILogger<EnrollmentService> logger, IUserContext user)
        {
            _db = db;
            _logger = logger;
            _user = user;
        }

        // ------------ helpers ------------
        private async Task<Guid?> ResolveTeacherIdForCurrentUserAsync()
        {
            var appUserId = _user.UserId;
            if (string.IsNullOrWhiteSpace(appUserId)) return null;

            var teacherId = await _db.Teachers
                .Where(t => t.AppUserId == appUserId)
                .Select(t => t.Id)
                .FirstOrDefaultAsync();

            return teacherId == Guid.Empty ? null : teacherId;
        }

        private IQueryable<Enrollment> ApplyVisibility(IQueryable<Enrollment> q)
        {
            if (_user.IsInRole(Roles.Admin)) return q;

            if (_user.IsInRole(Roles.Teacher))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var teacherId = _db.Teachers.Where(t => t.AppUserId == appUserId).Select(t => t.Id).FirstOrDefault();
                if (teacherId == Guid.Empty) return q.Where(_ => false);

                return q.Where(e => e.Course.TeacherId == teacherId);
            }

            if (_user.IsInRole(Roles.Student))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var studentId = _db.Students.Where(s => s.AppUserId == appUserId).Select(s => s.Id).FirstOrDefault();
                if (studentId == Guid.Empty) return q.Where(_ => false);

                return q.Where(e => e.StudentId == studentId);
            }

            if (_user.IsInRole(Roles.Parent))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var parentId = _db.Parents.Where(p => p.AppUserId == appUserId).Select(p => p.Id).FirstOrDefault();
                if (parentId == Guid.Empty) return q.Where(_ => false);

                var childIds = _db.StudentParents.Where(sp => sp.ParentId == parentId).Select(sp => sp.StudentId);
                return q.Where(e => childIds.Contains(e.StudentId));
            }

            return q.Where(_ => false);
        }

        private static EnrollmentReadDto Map(Enrollment e) => new()
        {
            StudentId = e.StudentId,
            StudentName = e.Student.FullName,
            StudentEmail = e.Student.Email,
            CourseId = e.CourseId,
            CourseTitle = e.Course.Title,
            EnrolledAtUtc = e.EnrolledAtUtc
        };

        // ------------ commands ------------
        public async Task EnrollAsync(EnrollStudentDto dto, string performedByUserId)
        {
            if (!(_user.IsInRole(Roles.Admin) || _user.IsInRole(Roles.Teacher)))
                throw new UnauthorizedAccessException("Only Admin or Teacher can enroll students.");

            var studentExists = await _db.Students.AnyAsync(s => s.Id == dto.StudentId);
            if (!studentExists) throw new KeyNotFoundException("Student not found.");

            var course = await _db.Courses.Select(c => new { c.Id, c.TeacherId })
                                          .FirstOrDefaultAsync(c => c.Id == dto.CourseId)
                        ?? throw new KeyNotFoundException("Course not found.");

            if (_user.IsInRole(Roles.Teacher))
            {
                var meTeacherId = await ResolveTeacherIdForCurrentUserAsync();
                if (!meTeacherId.HasValue || course.TeacherId != meTeacherId.Value)
                    throw new UnauthorizedAccessException("Teacher can only enroll to their own course.");
            }

            var exists = await _db.Enrollments
                .AnyAsync(e => e.StudentId == dto.StudentId && e.CourseId == dto.CourseId);
            if (exists) return;

            _db.Enrollments.Add(new Enrollment
            {
                StudentId = dto.StudentId,
                CourseId = dto.CourseId,
                EnrolledAtUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            _logger.LogInformation("Student {StudentId} enrolled to Course {CourseId} by {User}.",
                dto.StudentId, dto.CourseId, performedByUserId);
        }

        public async Task UnenrollAsync(UnenrollStudentDto dto, string performedByUserId)
        {
            if (!(_user.IsInRole(Roles.Admin) || _user.IsInRole(Roles.Teacher)))
                throw new UnauthorizedAccessException("Only Admin or Teacher can unenroll students.");

            var enrollment = await _db.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == dto.StudentId && e.CourseId == dto.CourseId);

            if (enrollment is null) return; // idempotent

            if (_user.IsInRole(Roles.Teacher))
            {
                var meTeacherId = await ResolveTeacherIdForCurrentUserAsync();
                var course = await _db.Courses.Where(c => c.Id == dto.CourseId).Select(c => new { c.TeacherId }).FirstAsync();
                if (!meTeacherId.HasValue || course.TeacherId != meTeacherId.Value)
                    throw new UnauthorizedAccessException("Teacher can only unenroll from their own course.");
            }

            _db.Enrollments.Remove(enrollment);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Student {StudentId} unenrolled from Course {CourseId} by {User}.", dto.StudentId, dto.CourseId, performedByUserId);
        }

        // ------------ queries ------------
        public async Task<PagedResult<EnrollmentReadDto>> SearchAsync(EnrollmentFilter filter)
        {
            var q = ApplyVisibility(_db.Enrollments.AsNoTracking());

            if (filter.StudentId.HasValue)
                q = q.Where(e => e.StudentId == filter.StudentId.Value);
            if (filter.CourseId.HasValue)
                q = q.Where(e => e.CourseId == filter.CourseId.Value);

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(e => e.EnrolledAtUtc)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(e => new EnrollmentReadDto
                {
                    StudentId = e.StudentId,
                    StudentName = e.Student.FullName,
                    StudentEmail = e.Student.Email,
                    CourseId = e.CourseId,
                    CourseTitle = e.Course.Title,
                    EnrolledAtUtc = e.EnrolledAtUtc
                })
                .ToListAsync();

            return new PagedResult<EnrollmentReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }


        public async Task<IReadOnlyList<EnrollmentReadDto>> GetByCourseAsync(Guid courseId)
        {
            var q = ApplyVisibility(_db.Enrollments.AsNoTracking())
                .Where(e => e.CourseId == courseId)
                .OrderByDescending(e => e.EnrolledAtUtc);

            return await q.Select(e => new EnrollmentReadDto
            {
                StudentId = e.StudentId,
                StudentName = e.Student.FullName,
                StudentEmail = e.Student.Email,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                EnrolledAtUtc = e.EnrolledAtUtc
            }).ToListAsync();
        }

        public async Task<IReadOnlyList<EnrollmentReadDto>> GetByStudentAsync(Guid studentId)
        {
            var q = ApplyVisibility(_db.Enrollments.AsNoTracking())
                .Where(e => e.StudentId == studentId)
                .OrderByDescending(e => e.EnrolledAtUtc);

            return await q.Select(e => new EnrollmentReadDto
            {
                StudentId = e.StudentId,
                StudentName = e.Student.FullName,
                StudentEmail = e.Student.Email,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                EnrolledAtUtc = e.EnrolledAtUtc
            }).ToListAsync();
        }



        public async Task<IReadOnlyList<EnrollmentReadDto>> GetMyEnrollmentsAsync()
        {
            if (_user.IsInRole(Roles.Student))
            {
                var uid = _user.UserId;
                var sid = await _db.Students.Where(s => s.AppUserId == uid)
                                            .Select(s => s.Id)
                                            .FirstOrDefaultAsync();
                if (sid == Guid.Empty) return Array.Empty<EnrollmentReadDto>();

                return await _db.Enrollments.AsNoTracking()
                    .Where(e => e.StudentId == sid)
                    .OrderByDescending(e => e.EnrolledAtUtc)
                    .Select(e => new EnrollmentReadDto
                    {
                        StudentId = e.StudentId,
                        StudentName = e.Student.FullName,
                        StudentEmail = e.Student.Email,
                        CourseId = e.CourseId,
                        CourseTitle = e.Course.Title,
                        EnrolledAtUtc = e.EnrolledAtUtc
                    })
                    .ToListAsync();
            }

            if (_user.IsInRole(Roles.Parent))
            {
                var uid = _user.UserId;
                var pid = await _db.Parents.Where(p => p.AppUserId == uid)
                                           .Select(p => p.Id)
                                           .FirstOrDefaultAsync();
                if (pid == Guid.Empty) return Array.Empty<EnrollmentReadDto>();

                var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid)
                                                 .Select(sp => sp.StudentId);

                return await _db.Enrollments.AsNoTracking()
                    .Where(e => childIds.Contains(e.StudentId))
                    .OrderByDescending(e => e.EnrolledAtUtc)
                    .Select(e => new EnrollmentReadDto
                    {
                        StudentId = e.StudentId,
                        StudentName = e.Student.FullName,
                        StudentEmail = e.Student.Email,
                        CourseId = e.CourseId,
                        CourseTitle = e.Course.Title,
                        EnrolledAtUtc = e.EnrolledAtUtc
                    })
                    .ToListAsync();
            }

            return Array.Empty<EnrollmentReadDto>();
        }
    }
}
