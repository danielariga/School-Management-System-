
    using global::SchoolManagementSystem.Domain.Abstractions;
    using global::SchoolManagementSystem.Infrastructure.Data;
    using global::SchoolManagementSystem.Shared.Abstractions;
    using global::SchoolManagementSystem.Shared.Constants;
    using global::SchoolManagementSystem.Shared.DTOs.Common;
    using global::SchoolManagementSystem.Shared.DTOs.Grades;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;

namespace SchoolManagementSystem.Infrastructure.Services.Grades
{
    public sealed class GradeService : IGradeService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<GradeService> _logger;
        private readonly IUserContext _user;

        public GradeService(SchoolDbContext db, ILogger<GradeService> logger, IUserContext user)
        {
            _db = db; _logger = logger; _user = user;
        }

        // ---------- helpers ----------
        private static GradeReadDto Project(Domain.Entities.Grade g) => new()
        {
            Id = g.Id,
            StudentId = g.StudentId,
            StudentName = g.Student.FullName,
            CourseId = g.CourseId,
            CourseTitle = g.Course.Title,
            Value = g.Value,
            Comment = g.Comment,
            AwardedAtUtc = g.AwardedAtUtc,
            CreatedAtUtc = g.CreatedAtUtc,
            UpdatedAtUtc = g.UpdatedAtUtc
        };

        private async Task<Guid?> GetTeacherIdForCurrentUserAsync()
        {
            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var tid = await _db.Teachers.Where(t => t.AppUserId == uid).Select(t => t.Id).FirstOrDefaultAsync();
            return tid == Guid.Empty ? null : tid;
        }

        private IQueryable<Domain.Entities.Grade> VisibleGrades(IQueryable<Domain.Entities.Grade> q)
        {
            if (_user.IsInRole(Roles.Admin)) return q;

            if (_user.IsInRole(Roles.Teacher))
            {
                var uid = _user.UserId;
                var teacherId = _db.Teachers.Where(t => t.AppUserId == uid).Select(t => t.Id).FirstOrDefault();
                if (teacherId == Guid.Empty) return q.Where(_ => false);

                // grades in courses taught by teacher
                var courseIds = _db.Courses.Where(c => c.TeacherId == teacherId).Select(c => c.Id);
                return q.Where(g => courseIds.Contains(g.CourseId));
            }

            if (_user.IsInRole(Roles.Student))
            {
                var uid = _user.UserId;
                return q.Where(g => g.Student.AppUserId == uid);
            }

            if (_user.IsInRole(Roles.Parent))
            {
                var uid = _user.UserId;
                var parentId = _db.Parents.Where(p => p.AppUserId == uid).Select(p => p.Id).FirstOrDefault();
                if (parentId == Guid.Empty) return q.Where(_ => false);

                var childIds = _db.StudentParents.Where(sp => sp.ParentId == parentId).Select(sp => sp.StudentId);
                return q.Where(g => childIds.Contains(g.StudentId));
            }

            return q.Where(_ => false);
        }

        private async Task EnsureTeacherOwnsCourseAsync(Guid courseId)
        {
            if (_user.IsInRole(Roles.Admin)) return;

            if (!_user.IsInRole(Roles.Teacher))
                throw new UnauthorizedAccessException("Only Admin/Teacher can modify grades.");

            var teacherId = await GetTeacherIdForCurrentUserAsync();
            if (teacherId is null) throw new UnauthorizedAccessException("Not a teacher.");

            var owns = await _db.Courses.AnyAsync(c => c.Id == courseId && c.TeacherId == teacherId);
            if (!owns) throw new UnauthorizedAccessException("You can only manage grades for your own courses.");
        }

        // ---------- commands ----------
        public async Task<Guid> CreateAsync(GradeCreateDto dto, string performedByUserId)
        {
            await EnsureTeacherOwnsCourseAsync(dto.CourseId);

            // validate student enrolled in course?
            var enrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == dto.CourseId && e.StudentId == dto.StudentId);
            if (!enrolled) throw new InvalidOperationException("Student is not enrolled in this course.");

            var entity = new Domain.Entities.Grade
            {
                StudentId = dto.StudentId,
                CourseId = dto.CourseId,
                Value = dto.Value,
                Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
                AwardedAtUtc = dto.AwardedAtUtc ?? DateTime.UtcNow
            };

            _db.Grades.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Grade {GradeId} created by {User}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, GradeUpdateDto dto, string performedByUserId)
        {
            var entity = await _db.Grades.FirstOrDefaultAsync(g => g.Id == id)
                ?? throw new KeyNotFoundException("Grade not found.");

            await EnsureTeacherOwnsCourseAsync(entity.CourseId);

            entity.Value = dto.Value;
            entity.Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim();
            entity.AwardedAtUtc = dto.AwardedAtUtc ?? entity.AwardedAtUtc;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Grade {GradeId} updated by {User}.", entity.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            var entity = await _db.Grades.FirstOrDefaultAsync(g => g.Id == id);
            if (entity is null) return;

            await EnsureTeacherOwnsCourseAsync(entity.CourseId);

            _db.Grades.Remove(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Grade {GradeId} deleted by {User}.", id, performedByUserId);
        }

        // ---------- queries ----------
        public async Task<GradeReadDto?> GetByIdAsync(Guid id)
        {
            var q = VisibleGrades(_db.Grades.AsNoTracking()).Where(x => x.Id == id);

            var g = await q.Select(g => new GradeReadDto
            {
                Id = g.Id,
                StudentId = g.StudentId,
                StudentName = g.Student.FullName,
                CourseId = g.CourseId,
                CourseTitle = g.Course.Title,
                Value = g.Value,
                Comment = g.Comment,
                AwardedAtUtc = g.AwardedAtUtc,
                CreatedAtUtc = g.CreatedAtUtc,
                UpdatedAtUtc = g.UpdatedAtUtc
            }).FirstOrDefaultAsync();

            return g;
        }


        public async Task<PagedResult<GradeReadDto>> SearchAsync(GradeFilter filter)
        {
            var q = VisibleGrades(_db.Grades.AsNoTracking());

            if (filter.StudentId.HasValue) q = q.Where(g => g.StudentId == filter.StudentId.Value);
            if (filter.CourseId.HasValue) q = q.Where(g => g.CourseId == filter.CourseId.Value);
            if (filter.FromUtc.HasValue) q = q.Where(g => g.AwardedAtUtc >= filter.FromUtc.Value);
            if (filter.ToUtc.HasValue) q = q.Where(g => g.AwardedAtUtc <= filter.ToUtc.Value);

            var sortBy = (filter.SortBy ?? "awardedat").Trim().ToLowerInvariant();
            var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            q = sortBy switch
            {
                "value" => desc ? q.OrderByDescending(g => g.Value) : q.OrderBy(g => g.Value),
                "createdat" => desc ? q.OrderByDescending(g => g.CreatedAtUtc) : q.OrderBy(g => g.CreatedAtUtc),
                _ => desc ? q.OrderByDescending(g => g.AwardedAtUtc) : q.OrderBy(g => g.AwardedAtUtc),
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();

            var items = await q
                .Skip((page - 1) * size)
                .Take(size)
                .Select(g => new GradeReadDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = g.Student.FullName,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    Comment = g.Comment,
                    AwardedAtUtc = g.AwardedAtUtc,
                    CreatedAtUtc = g.CreatedAtUtc,
                    UpdatedAtUtc = g.UpdatedAtUtc
                })
                .ToListAsync();

            return new PagedResult<GradeReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }


        public async Task<IReadOnlyList<GradeReadDto>> GetByStudentAsync(Guid studentId)
        {
            return await VisibleGrades(_db.Grades.AsNoTracking())
                .Where(g => g.StudentId == studentId)
                .OrderByDescending(g => g.AwardedAtUtc)
                .Select(g => new GradeReadDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = g.Student.FullName,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    Comment = g.Comment,
                    AwardedAtUtc = g.AwardedAtUtc,
                    CreatedAtUtc = g.CreatedAtUtc,
                    UpdatedAtUtc = g.UpdatedAtUtc
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<GradeReadDto>> GetByCourseAsync(Guid courseId)
        {
            return await VisibleGrades(_db.Grades.AsNoTracking())
                .Where(g => g.CourseId == courseId)
                .OrderByDescending(g => g.AwardedAtUtc)
                .Select(g => new GradeReadDto
                {
                    Id = g.Id,
                    StudentId = g.StudentId,
                    StudentName = g.Student.FullName,
                    CourseId = g.CourseId,
                    CourseTitle = g.Course.Title,
                    Value = g.Value,
                    Comment = g.Comment,
                    AwardedAtUtc = g.AwardedAtUtc,
                    CreatedAtUtc = g.CreatedAtUtc,
                    UpdatedAtUtc = g.UpdatedAtUtc
                })
                .ToListAsync();
        }

        public async Task<IReadOnlyList<GradeReadDto>> GetMyGradesAsync()
        {
            if (_user.IsInRole(Roles.Student))
            {
                var uid = _user.UserId;
                return await _db.Grades.AsNoTracking()
                    .Where(g => g.Student.AppUserId == uid)
                    .OrderByDescending(g => g.AwardedAtUtc)
                    .Select(g => new GradeReadDto
                    {
                        Id = g.Id,
                        StudentId = g.StudentId,
                        StudentName = g.Student.FullName,
                        CourseId = g.CourseId,
                        CourseTitle = g.Course.Title,
                        Value = g.Value,
                        Comment = g.Comment,
                        AwardedAtUtc = g.AwardedAtUtc,
                        CreatedAtUtc = g.CreatedAtUtc,
                        UpdatedAtUtc = g.UpdatedAtUtc
                    })
                    .ToListAsync();
            }
            return Array.Empty<GradeReadDto>();
        }

        public async Task<IReadOnlyList<GradeReadDto>> GetMyChildGradesAsync()
        {
            if (_user.IsInRole(Roles.Parent))
            {
                var uid = _user.UserId;
                var pid = await _db.Parents.Where(p => p.AppUserId == uid).Select(p => p.Id).FirstOrDefaultAsync();
                if (pid == Guid.Empty) return Array.Empty<GradeReadDto>();

                var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid).Select(sp => sp.StudentId);

                return await _db.Grades.AsNoTracking()
                    .Where(g => childIds.Contains(g.StudentId))
                    .OrderByDescending(g => g.AwardedAtUtc)
                    .Select(g => new GradeReadDto
                    {
                        Id = g.Id,
                        StudentId = g.StudentId,
                        StudentName = g.Student.FullName,
                        CourseId = g.CourseId,
                        CourseTitle = g.Course.Title,
                        Value = g.Value,
                        Comment = g.Comment,
                        AwardedAtUtc = g.AwardedAtUtc,
                        CreatedAtUtc = g.CreatedAtUtc,
                        UpdatedAtUtc = g.UpdatedAtUtc
                    })
                    .ToListAsync();
            }
            return Array.Empty<GradeReadDto>();
        }

    }
}


