using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Teachers;

namespace SchoolManagementSystem.Infrastructure.Services.Teachers
{
    public sealed class TeacherService : ITeacherService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<TeacherService> _logger;
        private readonly IUserContext _user;

        public TeacherService(SchoolDbContext db, ILogger<TeacherService> logger, IUserContext user)
        {
            _db = db;
            _logger = logger;
            _user = user;
        }

        // ---------- helpers ----------
        private static TeacherReadDto MapTeacherEntityToDto(Domain.Entities.Teacher t, int coursesCount) => new()
        {
            Id = t.Id,
            FullName = t.FullName,
            Email = t.Email,
            AppUserId = t.AppUserId,
            CoursesCount = coursesCount,
            CreatedAtUtc = t.CreatedAtUtc,
            UpdatedAtUtc = t.UpdatedAtUtc
        };

        private static string NormalizeSort(string? sortBy)
            => string.IsNullOrWhiteSpace(sortBy) ? "createdat" : sortBy.Trim().ToLowerInvariant();

        private static bool IsDesc(string? dir)
            => string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

        // ---------- commands (Admin) ----------
        public async Task<Guid> CreateAsync(TeacherCreateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can create teachers.");

            var entity = new Domain.Entities.Teacher
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.Trim(),
                AppUserId = string.IsNullOrWhiteSpace(dto.AppUserId) ? null : dto.AppUserId.Trim()
            };

            _db.Teachers.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Teacher {TeacherId} created by {User}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, TeacherUpdateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can update teachers.");

            var entity = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id)
                ?? throw new KeyNotFoundException("Teacher not found.");

            entity.FullName = dto.FullName.Trim();
            entity.Email = dto.Email.Trim();
            entity.AppUserId = string.IsNullOrWhiteSpace(dto.AppUserId) ? null : dto.AppUserId.Trim();

            await _db.SaveChangesAsync();
            _logger.LogInformation("Teacher {TeacherId} updated by {User}.", entity.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can delete teachers.");

            var entity = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == id);
            if (entity is null) return;

            // Optional: guard if teacher owns courses; either cascade or block
            var hasCourses = await _db.Courses.AnyAsync(c => c.TeacherId == id);
            if (hasCourses)
                throw new InvalidOperationException("Cannot delete a teacher who still owns courses.");

            _db.Teachers.Remove(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Teacher {TeacherId} deleted by {User}.", id, performedByUserId);
        }

        // ---------- queries ----------
        public async Task<TeacherReadDto?> GetByIdAsync(Guid id)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can view any teacher. Use /me for your own profile.");

            var t = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (t is null) return null;

            var count = await _db.Courses.CountAsync(c => c.TeacherId == t.Id);
            return MapTeacherEntityToDto(t, count);
        }

        public async Task<PagedResult<TeacherReadDto>> SearchAsync(TeacherFilter filter)
        {
            if (!_user.IsInRole(Roles.Admin))
            {
                // Only Admin can list/search all teachers
                return new PagedResult<TeacherReadDto>
                {
                    Page = filter.Page,
                    PageSize = filter.PageSize,
                    TotalCount = 0,
                    Items = Array.Empty<TeacherReadDto>()
                };
            }

            var q = _db.Teachers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var qtext = filter.Query.Trim();
                q = q.Where(t => t.FullName.Contains(qtext) || t.Email.Contains(qtext));
            }

            var sort = NormalizeSort(filter.SortBy);
            var desc = IsDesc(filter.SortDir);

            q = sort switch
            {
                "fullname" => desc ? q.OrderByDescending(t => t.FullName) : q.OrderBy(t => t.FullName),
                "email" => desc ? q.OrderByDescending(t => t.Email) : q.OrderBy(t => t.Email),
                _ => desc ? q.OrderByDescending(t => t.CreatedAtUtc) : q.OrderBy(t => t.CreatedAtUtc)
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();

            var items = await q
                .Skip((page - 1) * size)
                .Take(size)
                .Select(t => new TeacherReadDto
                {
                    Id = t.Id,
                    FullName = t.FullName,
                    Email = t.Email,
                    AppUserId = t.AppUserId,
                    CoursesCount = _db.Courses.Count(c => c.TeacherId == t.Id),
                    CreatedAtUtc = t.CreatedAtUtc,
                    UpdatedAtUtc = t.UpdatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<TeacherReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }

        // ---------- me (Teacher) ----------
        public async Task<TeacherReadDto?> GetMyProfileAsync()
        {
            if (!_user.IsInRole(Roles.Teacher)) return null;

            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var t = await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(x => x.AppUserId == uid);
            if (t is null) return null;

            var count = await _db.Courses.CountAsync(c => c.TeacherId == t.Id);
            return MapTeacherEntityToDto(t, count);
        }

        public async Task UpdateMyProfileAsync(TeacherUpdateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Teacher))
                throw new UnauthorizedAccessException("Only a teacher can update their own profile.");

            var uid = _user.UserId;
            var entity = await _db.Teachers.FirstOrDefaultAsync(t => t.AppUserId == uid)
                ?? throw new KeyNotFoundException("Your teacher profile was not found.");

            entity.FullName = dto.FullName.Trim();
            entity.Email = dto.Email.Trim();
            // AppUserId change not allowed here (only admin path)

            await _db.SaveChangesAsync();
            _logger.LogInformation("Teacher {TeacherId} self-updated by {User}.", entity.Id, performedByUserId);
        }

        public async Task<PagedResult<TeacherCourseReadDto>> GetMyCoursesAsync(int page, int pageSize)
        {
            if (!_user.IsInRole(Roles.Teacher))
                return new PagedResult<TeacherCourseReadDto> { Page = page, PageSize = pageSize, TotalCount = 0, Items = Array.Empty<TeacherCourseReadDto>() };

            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid))
                return new PagedResult<TeacherCourseReadDto> { Page = page, PageSize = pageSize, TotalCount = 0, Items = Array.Empty<TeacherCourseReadDto>() };

            var teacherId = await _db.Teachers.Where(t => t.AppUserId == uid).Select(t => t.Id).FirstOrDefaultAsync();
            if (teacherId == Guid.Empty)
                return new PagedResult<TeacherCourseReadDto> { Page = page, PageSize = pageSize, TotalCount = 0, Items = Array.Empty<TeacherCourseReadDto>() };

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 1 or > 200 ? 10 : pageSize;

            var q = _db.Courses.AsNoTracking().Where(c => c.TeacherId == teacherId);

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(c => c.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new TeacherCourseReadDto
                {
                    CourseId = c.Id,
                    Title = c.Title,
                    CreditHours = c.CreditHours,
                    StudentsCount = _db.Enrollments.Count(e => e.CourseId == c.Id),
                    CreatedAtUtc = c.CreatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<TeacherCourseReadDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                Items = items
            };
        }
    }
}
