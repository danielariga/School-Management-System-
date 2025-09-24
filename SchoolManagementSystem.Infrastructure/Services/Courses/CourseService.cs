using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Courses;

namespace SchoolManagementSystem.Infrastructure.Services.Courses
{
    public sealed class CourseService : ICourseService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<CourseService> _logger;
        private readonly IUserContext _user;

        public CourseService(SchoolDbContext db, ILogger<CourseService> logger, IUserContext user)
        {
            _db = db;
            _logger = logger;
            _user = user;
        }

        // ---------- helpers ----------
        private static CourseReadDto Map(Course c) => new()
        {
            Id = c.Id,
            Title = c.Title,
            CreditHours = c.CreditHours,
            TeacherId = c.TeacherId,
            TeacherName = c.Teacher?.FullName,
            CreatedAtUtc = c.CreatedAtUtc,
            UpdatedAtUtc = c.UpdatedAtUtc
        };

        private IQueryable<Course> ApplyVisibility(IQueryable<Course> q)
        {
            if (_user.IsInRole(Roles.Admin)) return q;

            if (_user.IsInRole(Roles.Teacher))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var teacherId = _db.Teachers
                    .Where(t => t.AppUserId == appUserId)
                    .Select(t => t.Id)
                    .FirstOrDefault();

                if (teacherId == Guid.Empty) return q.Where(_ => false);
                return q.Where(c => c.TeacherId == teacherId);
            }

            if (_user.IsInRole(Roles.Student))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var studentId = _db.Students
                    .Where(s => s.AppUserId == appUserId)
                    .Select(s => s.Id)
                    .FirstOrDefault();

                if (studentId == Guid.Empty) return q.Where(_ => false);

                var courseIds = _db.Enrollments
                    .Where(e => e.StudentId == studentId)
                    .Select(e => e.CourseId);

                return q.Where(c => courseIds.Contains(c.Id));
            }

            if (_user.IsInRole(Roles.Parent))
            {
                var appUserId = _user.UserId;
                if (string.IsNullOrWhiteSpace(appUserId)) return q.Where(_ => false);

                var parentId = _db.Parents
                    .Where(p => p.AppUserId == appUserId)
                    .Select(p => p.Id)
                    .FirstOrDefault();

                if (parentId == Guid.Empty) return q.Where(_ => false);

                var childIds = _db.StudentParents
                    .Where(sp => sp.ParentId == parentId)
                    .Select(sp => sp.StudentId);

                var courseIds = _db.Enrollments
                    .Where(e => childIds.Contains(e.StudentId))
                    .Select(e => e.CourseId)
                    .Distinct();

                return q.Where(c => courseIds.Contains(c.Id));
            }

            return q.Where(_ => false);
        }

        private async Task<bool> TeacherOwnsAsync(Guid courseId, CancellationToken ct = default)
        {
            var appUserId = _user.UserId;
            if (string.IsNullOrWhiteSpace(appUserId)) return false;

            var teacherId = await _db.Teachers
                .Where(t => t.AppUserId == appUserId)
                .Select(t => t.Id)
                .FirstOrDefaultAsync(ct);

            if (teacherId == Guid.Empty) return false;

            return await _db.Courses.AnyAsync(c => c.Id == courseId && c.TeacherId == teacherId, ct);
        }

        private static void ValidateCourseInput(string title, int creditHours)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title is required.", nameof(title));

            // Keep aligned with DTO validation attributes (1..10)
            if (creditHours < 1 || creditHours > 10)
                throw new ArgumentOutOfRangeException(nameof(creditHours), "CreditHours must be between 1 and 10.");
        }

        // ---------- commands ----------
        public async Task<Guid> CreateAsync(CourseCreateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can create courses.");

            ValidateCourseInput(dto.Title, dto.CreditHours);

            if (dto.TeacherId.HasValue)
            {
                var exists = await _db.Teachers.AnyAsync(t => t.Id == dto.TeacherId.Value);
                if (!exists) throw new KeyNotFoundException("Assigned teacher not found.");
            }

            var entity = new Course
            {
                Title = dto.Title.Trim(),
                CreditHours = dto.CreditHours,
                TeacherId = dto.TeacherId
            };

            _db.Courses.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Course {CourseId} created by {User}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, CourseUpdateDto dto, string performedByUserId)
        {
            var entity = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id)
                ?? throw new KeyNotFoundException("Course not found.");

            var isOwnerTeacher = false;
            if (_user.IsInRole(Roles.Teacher))
                isOwnerTeacher = await TeacherOwnsAsync(id);

            if (!(_user.IsInRole(Roles.Admin) || isOwnerTeacher))
                throw new UnauthorizedAccessException("Not allowed to update this course.");

            ValidateCourseInput(dto.Title, dto.CreditHours);

            if (dto.TeacherId.HasValue)
            {
                var exists = await _db.Teachers.AnyAsync(t => t.Id == dto.TeacherId.Value);
                if (!exists) throw new KeyNotFoundException("Assigned teacher not found.");
            }

            entity.Title = dto.Title.Trim();
            entity.CreditHours = dto.CreditHours;
            entity.TeacherId = dto.TeacherId;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Course {CourseId} updated by {User}.", entity.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can delete courses.");

            var entity = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (entity is null) return;

            _db.Courses.Remove(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Course {CourseId} deleted by {User}.", id, performedByUserId);
        }

        public async Task AssignTeacherAsync(Guid id, Guid? teacherId, string performedByUserId)
        {
            var entity = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id)
                ?? throw new KeyNotFoundException("Course not found.");

            if (_user.IsInRole(Roles.Admin))
            {
                if (teacherId.HasValue)
                {
                    var exists = await _db.Teachers.AnyAsync(t => t.Id == teacherId.Value);
                    if (!exists) throw new KeyNotFoundException("Teacher not found.");
                }
                entity.TeacherId = teacherId;
            }
            else if (_user.IsInRole(Roles.Teacher))
            {
                var appUserId = _user.UserId;
                var meTeacherId = await _db.Teachers
                    .Where(t => t.AppUserId == appUserId)
                    .Select(t => t.Id)
                    .FirstOrDefaultAsync();

                if (meTeacherId == Guid.Empty)
                    throw new UnauthorizedAccessException("Not a teacher.");

                if (teacherId.HasValue && teacherId.Value != meTeacherId)
                    throw new UnauthorizedAccessException("Teacher can only assign themselves.");

                entity.TeacherId = teacherId; // null (unassign) or meTeacherId
            }
            else
            {
                throw new UnauthorizedAccessException("Not allowed to assign teacher.");
            }

            await _db.SaveChangesAsync();
            _logger.LogInformation("Course {CourseId} teacher set to {TeacherId} by {User}.", id, entity.TeacherId, performedByUserId);
        }

        // ---------- queries ----------
        public async Task<CourseReadDto?> GetByIdAsync(Guid id)
        {
            var q = ApplyVisibility(_db.Courses.AsNoTracking());
            var c = await q
                .Where(x => x.Id == id)
                .Select(x => new CourseReadDto
                {
                    Id = x.Id,
                    Title = x.Title,
                    CreditHours = x.CreditHours,
                    TeacherId = x.TeacherId,
                    TeacherName = x.Teacher != null ? x.Teacher.FullName : null,
                    CreatedAtUtc = x.CreatedAtUtc,
                    UpdatedAtUtc = x.UpdatedAtUtc
                })
                .FirstOrDefaultAsync();

            return c;
        }

        public async Task<PagedResult<CourseReadDto>> SearchAsync(CourseFilter filter)
        {
            var q = ApplyVisibility(_db.Courses.AsNoTracking());

            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var text = filter.Query.Trim();
                q = q.Where(c => EF.Functions.Like(c.Title, $"%{text}%"));
            }

            if (filter.TeacherId.HasValue)
                q = q.Where(c => c.TeacherId == filter.TeacherId.Value);

            var sortBy = (filter.SortBy ?? "CreatedAt").Trim().ToLowerInvariant();
            var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            q = sortBy switch
            {
                "title" =>
                    desc ? q.OrderByDescending(c => c.Title) : q.OrderBy(c => c.Title),

                "credithours" =>
                    desc ? q.OrderByDescending(c => c.CreditHours) : q.OrderBy(c => c.CreditHours),

                "created" or "createdat" or "createdatutc" =>
                    desc ? q.OrderByDescending(c => c.CreatedAtUtc) : q.OrderBy(c => c.CreatedAtUtc),

                _ =>
                    desc ? q.OrderByDescending(c => c.CreatedAtUtc) : q.OrderBy(c => c.CreatedAtUtc)
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();

            var items = await q
                .Skip((page - 1) * size)
                .Take(size)
                .Select(c => new CourseReadDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CreditHours = c.CreditHours,
                    TeacherId = c.TeacherId,
                    TeacherName = c.Teacher != null ? c.Teacher.FullName : null,
                    CreatedAtUtc = c.CreatedAtUtc,
                    UpdatedAtUtc = c.UpdatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<CourseReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }

        public async Task<IReadOnlyList<CourseStudentReadDto>> GetStudentsAsync(Guid courseId)
        {
            // ensure course is visible to caller
            var canSee = await ApplyVisibility(_db.Courses.AsNoTracking()).AnyAsync(c => c.Id == courseId);
            if (!canSee) throw new UnauthorizedAccessException("Not allowed to view this course.");

            var students = await _db.Enrollments
                .Where(e => e.CourseId == courseId)
                .Select(e => new CourseStudentReadDto
                {
                    StudentId = e.StudentId,
                    FullName = e.Student.FullName,
                    Email = e.Student.Email
                })
                .ToListAsync();

            return students;
        }

        public async Task<PagedResult<CourseReadDto>> GetMyEnrolledCoursesAsync(int page, int pageSize)
        {
            var appUserId = _user.UserId;
            if (!_user.IsInRole(Roles.Student) || string.IsNullOrWhiteSpace(appUserId))
                return new PagedResult<CourseReadDto> { Page = page, PageSize = pageSize, TotalCount = 0, Items = Array.Empty<CourseReadDto>() };

            var studentId = await _db.Students
                .Where(s => s.AppUserId == appUserId)
                .Select(s => s.Id)
                .FirstOrDefaultAsync();

            if (studentId == Guid.Empty)
                return new PagedResult<CourseReadDto> { Page = page, PageSize = pageSize, TotalCount = 0, Items = Array.Empty<CourseReadDto>() };

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 200 ? 10 : pageSize;

            var q = _db.Enrollments
                .AsNoTracking()
                .Where(e => e.StudentId == studentId);

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(e => e.EnrolledAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new CourseReadDto
                {
                    Id = e.Course.Id,
                    Title = e.Course.Title,
                    CreditHours = e.Course.CreditHours,
                    TeacherId = e.Course.TeacherId,
                    TeacherName = e.Course.Teacher != null ? e.Course.Teacher.FullName : null,
                    CreatedAtUtc = e.Course.CreatedAtUtc,
                    UpdatedAtUtc = e.Course.UpdatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<CourseReadDto> { Page = page, PageSize = pageSize, TotalCount = total, Items = items };
        }

        public async Task<PagedResult<CourseReadDto>> GetMyTeachingCoursesAsync(int page, int pageSize)
        {
            var appUserId = _user.UserId;
            if (!_user.IsInRole(Roles.Teacher) || string.IsNullOrWhiteSpace(appUserId))
                return new PagedResult<CourseReadDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = 0,
                    Items = Array.Empty<CourseReadDto>()
                };

            var teacherId = await _db.Teachers
                .Where(t => t.AppUserId == appUserId)
                .Select(t => t.Id)
                .FirstOrDefaultAsync();

            if (teacherId == Guid.Empty)
                return new PagedResult<CourseReadDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = 0,
                    Items = Array.Empty<CourseReadDto>()
                };

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 200 ? 10 : pageSize;

            var q = _db.Courses
                .AsNoTracking()
                .Where(c => c.TeacherId == teacherId);

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(c => c.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CourseReadDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CreditHours = c.CreditHours,
                    TeacherId = c.TeacherId,
                    TeacherName = c.Teacher != null ? c.Teacher.FullName : null,
                    CreatedAtUtc = c.CreatedAtUtc,
                    UpdatedAtUtc = c.UpdatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<CourseReadDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                Items = items
            };
        }
    }
}
