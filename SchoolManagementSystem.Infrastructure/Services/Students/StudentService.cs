using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Students;

namespace SchoolManagementSystem.Infrastructure.Services.Students
{
    public sealed class StudentService : IStudentService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<StudentService> _logger;
        private readonly IUserContext _user;

        public StudentService(SchoolDbContext db, ILogger<StudentService> logger, IUserContext user)
        {
            _db = db;
            _logger = logger;
            _user = user;
        }

        // -------------------- Helpers (visibility) --------------------
        private IQueryable<Student> ApplyVisibility(IQueryable<Student> q)
        {
            // Admin sees all
            if (_user.IsInRole(Roles.Admin)) return q;

            // Teacher: students enrolled in their courses
            if (_user.IsInRole(Roles.Teacher))
            {
                var uid = _user.UserId;
                if (string.IsNullOrWhiteSpace(uid)) return q.Where(_ => false);

                var teacherId = _db.Teachers
                    .Where(t => t.AppUserId == uid)
                    .Select(t => t.Id)
                    .FirstOrDefault();

                if (teacherId == Guid.Empty) return q.Where(_ => false);

                var taughtCourseIds = _db.Courses
                    .Where(c => c.TeacherId == teacherId)
                    .Select(c => c.Id);

                var visibleStudentIds = _db.Enrollments
                    .Where(e => taughtCourseIds.Contains(e.CourseId))
                    .Select(e => e.StudentId)
                    .Distinct();

                return q.Where(s => visibleStudentIds.Contains(s.Id));
            }

            // Student: only themselves
            if (_user.IsInRole(Roles.Student))
            {
                var userId = _user.UserId;
                if (userId is null) return q.Where(_ => false);

                var myStudentId = _db.Students
                    .Where(s => s.AppUserId == userId)
                    .Select(s => s.Id)
                    .FirstOrDefault();

                if (myStudentId == Guid.Empty) return q.Where(_ => false);
                return q.Where(s => s.Id == myStudentId);
            }

            // Parent: only their children
            if (_user.IsInRole(Roles.Parent))
            {
                var userId = _user.UserId;
                if (userId is null) return q.Where(_ => false);

                var myParentId = _db.Parents
                    .Where(p => p.AppUserId == userId)
                    .Select(p => p.Id)
                    .FirstOrDefault();

                if (myParentId == Guid.Empty) return q.Where(_ => false);

                var childIds = _db.StudentParents
                    .Where(sp => sp.ParentId == myParentId)
                    .Select(sp => sp.StudentId);

                return q.Where(s => childIds.Contains(s.Id));
            }

            // Unknown role: see nothing
            return q.Where(_ => false);
        }

        private static StudentReadDto Map(Student s) => new()
        {
            Id = s.Id,
            FullName = s.FullName,
            Email = s.Email,
            PhoneNumber = s.PhoneNumber,
            DateOfBirth = s.DateOfBirth,
            AppUserId = s.AppUserId,
            CreatedAtUtc = s.CreatedAtUtc,
            UpdatedAtUtc = s.UpdatedAtUtc
        };

        // -------------------- Commands --------------------
        public async Task<Guid> CreateAsync(StudentCreateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can create students.");

            var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("Email is required.");

            var duplicate = await _db.Students.AnyAsync(s => s.Email == email);
            if (duplicate) throw new InvalidOperationException("A student with this email already exists.");

            var entity = new Student
            {
                FullName = (dto.FullName ?? string.Empty).Trim(),
                Email = email,
                PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim(),
                DateOfBirth = dto.DateOfBirth,
                AppUserId = string.IsNullOrWhiteSpace(dto.AppUserId) ? null : dto.AppUserId
            };


            _db.Students.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Student {StudentId} created by {UserId}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, StudentUpdateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can update students.");

            var s = await _db.Students.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new KeyNotFoundException("Student not found.");

            var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.Equals(s.Email, email, StringComparison.Ordinal))
            {
                var exists = await _db.Students.AnyAsync(x => x.Email == email && x.Id != id);
                if (exists) throw new InvalidOperationException("A student with this email already exists.");
                s.Email = email;
            }

            s.FullName = (dto.FullName ?? string.Empty).Trim();
            s.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
            s.DateOfBirth = dto.DateOfBirth;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Student {StudentId} updated by {UserId}.", s.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can delete students.");

            var s = await _db.Students.FirstOrDefaultAsync(x => x.Id == id);
            if (s is null) return; // idempotent

            _db.Students.Remove(s);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Student {StudentId} deleted by {UserId}.", id, performedByUserId);
        }

        // -------------------- Queries --------------------
        public async Task<StudentReadDto?> GetByIdAsync(Guid id)
        {
            var q = ApplyVisibility(_db.Students.AsNoTracking());
            var s = await q.FirstOrDefaultAsync(x => x.Id == id);
            return s is null ? null : Map(s);
        }

        public async Task<PagedResult<StudentReadDto>> SearchAsync(StudentFilter filter)
        {
            var q = ApplyVisibility(_db.Students.AsNoTracking());

            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var text = $"%{filter.Query.Trim()}%";
                q = q.Where(s =>
                    EF.Functions.Like(s.FullName, text) ||
                    EF.Functions.Like(s.Email, text));
            }

            var sortBy = (filter.SortBy ?? "CreatedAt").ToLowerInvariant();
            var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            q = sortBy switch
            {
                "fullname" => desc ? q.OrderByDescending(s => s.FullName) : q.OrderBy(s => s.FullName),
                "email" => desc ? q.OrderByDescending(s => s.Email) : q.OrderBy(s => s.Email),
                _ => desc ? q.OrderByDescending(s => s.CreatedAtUtc) : q.OrderBy(s => s.CreatedAtUtc)
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();
            var items = await q
                .Skip((page - 1) * size)
                .Take(size)
                .Select(s => Map(s))
                .ToListAsync();

            return new PagedResult<StudentReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }

        public async Task<IReadOnlyList<StudentCourseReadDto>> GetCoursesAsync(Guid studentId)
        {
            // visibility guard: user must be able to see this student first
            var canSee = await ApplyVisibility(_db.Students.AsNoTracking()).AnyAsync(s => s.Id == studentId);
            if (!canSee) throw new UnauthorizedAccessException("Not allowed to view this student's courses.");

            var courses = await _db.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => new StudentCourseReadDto
                {
                    CourseId = e.Course.Id,
                    Title = e.Course.Title,
                    CreditHours = e.Course.CreditHours,
                    TeacherId = e.Course.TeacherId,
                    TeacherName = e.Course.Teacher != null ? e.Course.Teacher.FullName : null
                })
                .ToListAsync();

            return courses;
        }

        public async Task<IReadOnlyList<StudentGradeReadDto>> GetGradesAsync(Guid studentId)
        {
            var canSee = await ApplyVisibility(_db.Students.AsNoTracking()).AnyAsync(s => s.Id == studentId);
            if (!canSee) throw new UnauthorizedAccessException("Not allowed to view this student's grades.");

            var grades = await _db.Grades
                .Where(g => g.StudentId == studentId)
                .OrderByDescending(g => g.AwardedAtUtc)
                .Select(g => new StudentGradeReadDto
                {
                    GradeId = g.Id,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    AwardedAtUtc = g.AwardedAtUtc
                })
                .ToListAsync();

            return grades;
        }

        public async Task<IReadOnlyList<StudentAttendanceReadDto>> GetAttendanceAsync(Guid studentId, DateTime? fromUtc, DateTime? toUtc)
        {
            var canSee = await ApplyVisibility(_db.Students.AsNoTracking()).AnyAsync(s => s.Id == studentId);
            if (!canSee) throw new UnauthorizedAccessException("Not allowed to view this student's attendance.");

            var q = _db.AttendanceRecords
                .Where(a => a.StudentId == studentId);

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            var rows = await q
                .OrderByDescending(a => a.DateUtc)
                .Select(a => new StudentAttendanceReadDto
                {
                    AttendanceId = a.Id,
                    CourseId = a.CourseId,
                    CourseTitle = a.Course.Title,
                    Status = a.Status,
                    DateUtc = a.DateUtc
                })
                .ToListAsync();

            return rows;
        }

        // -------------------- "My" endpoints (Student/Parent) --------------------
        public async Task<StudentReadDto?> GetMyProfileAsync()
        {
            if (_user.IsInRole(Roles.Student))
            {
                var uid = _user.UserId;
                if (uid is null) return null;

                var me = await _db.Students.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.AppUserId == uid);

                return me is null ? null : Map(me);
            }

            if (_user.IsInRole(Roles.Parent))
            {
                // Parents may have multiple children; this returns null (profile is child's profile set)
                return null;
            }

            if (_user.IsInRole(Roles.Admin) || _user.IsInRole(Roles.Teacher))
                return null;

            return null;
        }

        public async Task<IReadOnlyList<StudentCourseReadDto>> GetMyCoursesAsync()
        {
            var my = await GetMyProfileAsync();
            if (my is null) throw new InvalidOperationException("No associated student profile.");

            return await GetCoursesAsync(my.Id);
        }

        public async Task<IReadOnlyList<StudentGradeReadDto>> GetMyGradesAsync()
        {
            var my = await GetMyProfileAsync();
            if (my is null) throw new InvalidOperationException("No associated student profile.");

            return await GetGradesAsync(my.Id);
        }

        public async Task<IReadOnlyList<StudentAttendanceReadDto>> GetMyAttendanceAsync(DateTime? fromUtc, DateTime? toUtc)
        {
            var my = await GetMyProfileAsync();
            if (my is null) throw new InvalidOperationException("No associated student profile.");

            return await GetAttendanceAsync(my.Id, fromUtc, toUtc);
        }
    }
}
