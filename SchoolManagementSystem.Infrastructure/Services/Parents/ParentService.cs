using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Parents;

namespace SchoolManagementSystem.Infrastructure.Services.Parents
{
    public sealed class ParentService : IParentService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<ParentService> _logger;
        private readonly IUserContext _user;

        public ParentService(SchoolDbContext db, ILogger<ParentService> logger, IUserContext user)
        {
            _db = db; _logger = logger; _user = user;
        }

        // ---------- helpers ----------
        private static ParentReadDto Map(Parent p) => new()
        {
            Id = p.Id,
            FullName = p.FullName,
            Email = p.Email,
            AppUserId = p.AppUserId,
            CreatedAtUtc = p.CreatedAtUtc,
            UpdatedAtUtc = p.UpdatedAtUtc
        };

        private IQueryable<Parent> ApplyVisibility(IQueryable<Parent> q)
        {
            // Admin can see all parents
            if (_user.IsInRole(Roles.Admin)) return q;

            // Parent sees only self (by AppUserId)
            if (_user.IsInRole(Roles.Parent))
            {
                var uid = _user.UserId;
                if (string.IsNullOrWhiteSpace(uid)) return q.Where(_ => false);
                return q.Where(p => p.AppUserId == uid);
            }

            // Teacher/Student: no parent data by default
            return q.Where(_ => false);
        }

        private async Task<Guid?> ResolveMyParentIdAsync()
        {
            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var pid = await _db.Parents
                .Where(p => p.AppUserId == uid)
                .Select(p => p.Id)
                .FirstOrDefaultAsync();

            return pid == Guid.Empty ? null : pid;
        }

        // ---------- commands (Admin) ----------
        public async Task<Guid> CreateAsync(ParentCreateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can create parent profiles.");

            var duplicate = await _db.Parents.AnyAsync(p => p.Email == dto.Email);
            if (duplicate) throw new InvalidOperationException("Parent with this email already exists.");

            var entity = new Parent
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.Trim(),
                AppUserId = string.IsNullOrWhiteSpace(dto.AppUserId) ? null : dto.AppUserId
            };

            _db.Parents.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Parent {ParentId} created by {UserId}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, ParentUpdateDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can update parent profiles.");

            var p = await _db.Parents.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new KeyNotFoundException("Parent not found.");

            if (!string.Equals(p.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _db.Parents.AnyAsync(x => x.Email == dto.Email && x.Id != id);
                if (exists) throw new InvalidOperationException("Parent with this email already exists.");
            }

            p.FullName = dto.FullName.Trim();
            p.Email = dto.Email.Trim();

            await _db.SaveChangesAsync();
            _logger.LogInformation("Parent {ParentId} updated by {UserId}.", p.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can delete parent profiles.");

            var p = await _db.Parents.FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return;

            _db.Parents.Remove(p);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Parent {ParentId} deleted by {UserId}.", id, performedByUserId);
        }

        public async Task LinkChildAsync(ParentLinkChildDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can link children.");

            var parentExists = await _db.Parents.AnyAsync(p => p.Id == dto.ParentId);
            if (!parentExists) throw new KeyNotFoundException("Parent not found.");

            var studentExists = await _db.Students.AnyAsync(s => s.Id == dto.StudentId);
            if (!studentExists) throw new KeyNotFoundException("Student not found.");

            var already = await _db.StudentParents
                .AnyAsync(sp => sp.ParentId == dto.ParentId && sp.StudentId == dto.StudentId);
            if (already) return; // idempotent

            _db.StudentParents.Add(new StudentParent
            {
                ParentId = dto.ParentId,
                StudentId = dto.StudentId
            });

            await _db.SaveChangesAsync();
            _logger.LogInformation("Linked Student {StudentId} to Parent {ParentId} by {UserId}.", dto.StudentId, dto.ParentId, performedByUserId);
        }

        public async Task UnlinkChildAsync(ParentUnlinkChildDto dto, string performedByUserId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can unlink children.");

            var link = await _db.StudentParents
                .FirstOrDefaultAsync(sp => sp.ParentId == dto.ParentId && sp.StudentId == dto.StudentId);

            if (link is null) return; // idempotent

            _db.StudentParents.Remove(link);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Unlinked Student {StudentId} from Parent {ParentId} by {UserId}.", dto.StudentId, dto.ParentId, performedByUserId);
        }

        // ---------- queries ----------
        public async Task<ParentReadDto?> GetByIdAsync(Guid id)
        {
            var p = await ApplyVisibility(_db.Parents.AsNoTracking())
                .FirstOrDefaultAsync(x => x.Id == id);

            return p is null ? null : Map(p);
        }

        public async Task<PagedResult<ParentReadDto>> SearchAsync(ParentFilter filter)
        {
            var q = ApplyVisibility(_db.Parents.AsNoTracking());

            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var text = filter.Query.Trim();
                q = q.Where(p => p.FullName.Contains(text) || p.Email.Contains(text));
            }

            var sortBy = (filter.SortBy ?? "created").Trim().ToLowerInvariant();
            var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            q = sortBy switch
            {
                "name" or "fullname" => desc ? q.OrderByDescending(p => p.FullName) : q.OrderBy(p => p.FullName),
                "email" => desc ? q.OrderByDescending(p => p.Email) : q.OrderBy(p => p.Email),
                _ => desc ? q.OrderByDescending(p => p.CreatedAtUtc) : q.OrderBy(p => p.CreatedAtUtc),
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();
            var items = await q.Skip((page - 1) * size)
                   .Take(size)
                   .Select(p => new ParentReadDto
                   {
                       Id = p.Id,
                       FullName = p.FullName,
                       Email = p.Email,
                       AppUserId = p.AppUserId,
                       CreatedAtUtc = p.CreatedAtUtc,
                       UpdatedAtUtc = p.UpdatedAtUtc
                   })
                   .ToListAsync();

            return new PagedResult<ParentReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }

        // ---------- "Me" ----------
        public async Task<ParentReadDto?> GetMyProfileAsync()
        {
            if (!_user.IsInRole(Roles.Parent)) return null;
            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var me = await _db.Parents.AsNoTracking()
                .FirstOrDefaultAsync(p => p.AppUserId == uid);

            return me is null ? null : Map(me);
        }

        public async Task<IReadOnlyList<ParentChildReadDto>> GetMyChildrenAsync()
        {
            var pid = await ResolveMyParentIdAsync();
            if (pid is null) return Array.Empty<ParentChildReadDto>();

            return await _db.StudentParents
                .Where(sp => sp.ParentId == pid.Value)
                .Select(sp => new ParentChildReadDto
                {
                    StudentId = sp.Student.Id,
                    FullName = sp.Student.FullName,
                    Email = sp.Student.Email
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildCourseReadDto>> GetMyChildrenCoursesAsync()
        {
            var pid = await ResolveMyParentIdAsync();
            if (pid is null) return Array.Empty<ParentChildCourseReadDto>();

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid.Value).Select(sp => sp.StudentId);

            return await _db.Enrollments
                .Where(e => childIds.Contains(e.StudentId))
                .Select(e => new ParentChildCourseReadDto
                {
                    StudentId = e.StudentId,
                    CourseId = e.CourseId,
                    CourseTitle = e.Course.Title,
                    CreditHours = e.Course.CreditHours,
                    TeacherId = e.Course.TeacherId,
                    TeacherName = e.Course.Teacher != null ? e.Course.Teacher.FullName : null
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildGradeReadDto>> GetMyChildrenGradesAsync()
        {
            var pid = await ResolveMyParentIdAsync();
            if (pid is null) return Array.Empty<ParentChildGradeReadDto>();

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid.Value).Select(sp => sp.StudentId);

            return await _db.Grades.AsNoTracking()
                .Where(g => childIds.Contains(g.StudentId))
                .OrderByDescending(g => g.AwardedAtUtc)
                .Select(g => new ParentChildGradeReadDto
                {
                    GradeId = g.Id,
                    StudentId = g.StudentId,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    Comment = g.Comment,
                    AwardedAtUtc = g.AwardedAtUtc
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildAttendanceReadDto>> GetMyChildrenAttendanceAsync(DateTime? fromUtc, DateTime? toUtc)
        {
            var pid = await ResolveMyParentIdAsync();
            if (pid is null) return Array.Empty<ParentChildAttendanceReadDto>();

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid.Value).Select(sp => sp.StudentId);

            var q = _db.AttendanceRecords.AsNoTracking()
                .Where(a => childIds.Contains(a.StudentId));

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                .Select(a => new ParentChildAttendanceReadDto
                {
                    AttendanceId = a.Id,
                    StudentId = a.StudentId,
                    CourseId = a.CourseId,
                    CourseTitle = a.Course.Title,
                    Status = a.Status,
                    DateUtc = a.DateUtc
                })
                .ToListAsync();
        }

        // ---------- Admin versions for specific parent ----------
        public async Task<IReadOnlyList<ParentChildReadDto>> GetChildrenAsync(Guid parentId)
        {
            // Admin only
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can view children of arbitrary parent.");

            return await _db.StudentParents
                .Where(sp => sp.ParentId == parentId)
                .Select(sp => new ParentChildReadDto
                {
                    StudentId = sp.StudentId,
                    FullName = sp.Student.FullName,
                    Email = sp.Student.Email
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildCourseReadDto>> GetChildrenCoursesAsync(Guid parentId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can view children courses of arbitrary parent.");

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == parentId).Select(sp => sp.StudentId);

            return await _db.Enrollments
                .Where(e => childIds.Contains(e.StudentId))
                .Select(e => new ParentChildCourseReadDto
                {
                    StudentId = e.StudentId,
                    CourseId = e.CourseId,
                    CourseTitle = e.Course.Title,
                    CreditHours = e.Course.CreditHours,
                    TeacherId = e.Course.TeacherId,
                    TeacherName = e.Course.Teacher != null ? e.Course.Teacher.FullName : null
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildGradeReadDto>> GetChildrenGradesAsync(Guid parentId)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can view children grades of arbitrary parent.");

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == parentId).Select(sp => sp.StudentId);

            return await _db.Grades.AsNoTracking()
                .Where(g => childIds.Contains(g.StudentId))
                .OrderByDescending(g => g.AwardedAtUtc)
                .Select(g => new ParentChildGradeReadDto
                {
                    GradeId = g.Id,
                    StudentId = g.StudentId,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    Comment = g.Comment,
                    AwardedAtUtc = g.AwardedAtUtc
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<ParentChildAttendanceReadDto>> GetChildrenAttendanceAsync(Guid parentId, DateTime? fromUtc, DateTime? toUtc)
        {
            if (!_user.IsInRole(Roles.Admin))
                throw new UnauthorizedAccessException("Only Admin can view children attendance of arbitrary parent.");

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == parentId).Select(sp => sp.StudentId);

            var q = _db.AttendanceRecords.AsNoTracking()
                .Where(a => childIds.Contains(a.StudentId));

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                .Select(a => new ParentChildAttendanceReadDto
                {
                    AttendanceId = a.Id,
                    StudentId = a.StudentId,
                    CourseId = a.CourseId,
                    CourseTitle = a.Course.Title,
                    Status = a.Status,
                    DateUtc = a.DateUtc
                })
                .ToListAsync();
        }
    }
}
