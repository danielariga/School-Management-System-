using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Attendance;
using SchoolManagementSystem.Shared.DTOs.Common;

namespace SchoolManagementSystem.Infrastructure.Services.Attendance
{
    public sealed class AttendanceService : IAttendanceService
    {
        private readonly SchoolDbContext _db;
        private readonly ILogger<AttendanceService> _logger;
        private readonly IUserContext _user;

        public AttendanceService(SchoolDbContext db, ILogger<AttendanceService> logger, IUserContext user)
        {
            _db = db; _logger = logger; _user = user;
        }

        // ---- helpers ----
        private static AttendanceReadDto Project(Domain.Entities.Attendance a) => new()
        {
            Id = a.Id,
            StudentId = a.StudentId,
            StudentName = a.Student.FullName,
            CourseId = a.CourseId,
            CourseTitle = a.Course.Title,
            Status = a.Status,
            DateUtc = a.DateUtc,
            CreatedAtUtc = a.CreatedAtUtc,
            UpdatedAtUtc = a.UpdatedAtUtc
        };

        private async Task<Guid?> CurrentTeacherIdAsync()
        {
            var uid = _user.UserId;
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var tid = await _db.Teachers.Where(t => t.AppUserId == uid).Select(t => t.Id).FirstOrDefaultAsync();
            return tid == Guid.Empty ? null : tid;
        }

        private IQueryable<Domain.Entities.Attendance> Visible(IQueryable<Domain.Entities.Attendance> q)
        {
            if (_user.IsInRole(Roles.Admin)) return q;

            if (_user.IsInRole(Roles.Teacher))
            {
                var uid = _user.UserId;
                var teacherId = _db.Teachers.Where(t => t.AppUserId == uid).Select(t => t.Id).FirstOrDefault();
                if (teacherId == Guid.Empty) return q.Where(_ => false);

                var courseIds = _db.Courses.Where(c => c.TeacherId == teacherId).Select(c => c.Id);
                return q.Where(a => courseIds.Contains(a.CourseId));
            }

            if (_user.IsInRole(Roles.Student))
            {
                var uid = _user.UserId;
                return q.Where(a => a.Student.AppUserId == uid);
            }

            if (_user.IsInRole(Roles.Parent))
            {
                var uid = _user.UserId;
                var pid = _db.Parents.Where(p => p.AppUserId == uid).Select(p => p.Id).FirstOrDefault();
                if (pid == Guid.Empty) return q.Where(_ => false);

                var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid).Select(sp => sp.StudentId);
                return q.Where(a => childIds.Contains(a.StudentId));
            }

            return q.Where(_ => false);
        }

        private async Task EnsureTeacherOwnsCourseAsync(Guid courseId)
        {
            if (_user.IsInRole(Roles.Admin)) return;

            if (!_user.IsInRole(Roles.Teacher))
                throw new UnauthorizedAccessException("Only Admin/Teacher can modify attendance.");

            var tid = await CurrentTeacherIdAsync();
            if (tid is null) throw new UnauthorizedAccessException("Not a teacher.");

            var owns = await _db.Courses.AnyAsync(c => c.Id == courseId && c.TeacherId == tid.Value);
            if (!owns) throw new UnauthorizedAccessException("You can only manage attendance in your own courses.");
        }

        private static void ValidateStatus(string status)
        {
            if (!AttendanceStatus.IsValid(status))
                throw new ArgumentException($"Invalid status '{status}'. Allowed: {string.Join(", ", AttendanceStatus.All)}");
        }

        // ---- commands ----
        public async Task<Guid> CreateAsync(AttendanceCreateDto dto, string performedByUserId)
        {
            await EnsureTeacherOwnsCourseAsync(dto.CourseId);
            ValidateStatus(dto.Status);

            // ensure student enrolled in course
            var enrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == dto.CourseId && e.StudentId == dto.StudentId);
            if (!enrolled) throw new InvalidOperationException("Student is not enrolled in this course.");

            var entity = new Domain.Entities.Attendance
            {
                StudentId = dto.StudentId,
                CourseId = dto.CourseId,
                Status = dto.Status,
                DateUtc = dto.DateUtc ?? DateTime.UtcNow
            };

            _db.AttendanceRecords.Add(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Attendance {AttendanceId} created by {User}.", entity.Id, performedByUserId);
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, AttendanceUpdateDto dto, string performedByUserId)
        {
            var entity = await _db.AttendanceRecords.FirstOrDefaultAsync(a => a.Id == id)
                ?? throw new KeyNotFoundException("Attendance not found.");

            await EnsureTeacherOwnsCourseAsync(entity.CourseId);
            ValidateStatus(dto.Status);

            entity.Status = dto.Status;
            entity.DateUtc = dto.DateUtc ?? entity.DateUtc;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Attendance {AttendanceId} updated by {User}.", entity.Id, performedByUserId);
        }

        public async Task DeleteAsync(Guid id, string performedByUserId)
        {
            var entity = await _db.AttendanceRecords.FirstOrDefaultAsync(a => a.Id == id);
            if (entity is null) return;

            await EnsureTeacherOwnsCourseAsync(entity.CourseId);

            _db.AttendanceRecords.Remove(entity);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Attendance {AttendanceId} deleted by {User}.", id, performedByUserId);
        }

        // ---- queries ----
        public async Task<AttendanceReadDto?> GetByIdAsync(Guid id)
        {
            var row = await Visible(_db.AttendanceRecords.AsNoTracking()
                            .Include(a => a.Student)
                            .Include(a => a.Course))
                        .FirstOrDefaultAsync(a => a.Id == id);

            return row is null ? null : Project(row);
        }

        public async Task<PagedResult<AttendanceReadDto>> SearchAsync(AttendanceFilter filter)
        {
            var q = Visible(_db.AttendanceRecords.AsNoTracking()
                        .Include(a => a.Student)
                        .Include(a => a.Course));

            if (filter.StudentId.HasValue) q = q.Where(a => a.StudentId == filter.StudentId.Value);
            if (filter.CourseId.HasValue) q = q.Where(a => a.CourseId == filter.CourseId.Value);
            if (!string.IsNullOrWhiteSpace(filter.Status)) q = q.Where(a => a.Status == filter.Status);
            if (filter.FromUtc.HasValue) q = q.Where(a => a.DateUtc >= filter.FromUtc.Value);
            if (filter.ToUtc.HasValue) q = q.Where(a => a.DateUtc <= filter.ToUtc.Value);

            var sortBy = (filter.SortBy ?? "date").Trim().ToLowerInvariant();
            var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            q = sortBy switch
            {
                "createdat" => desc ? q.OrderByDescending(a => a.CreatedAtUtc) : q.OrderBy(a => a.CreatedAtUtc),
                _ => desc ? q.OrderByDescending(a => a.DateUtc) : q.OrderBy(a => a.DateUtc)
            };

            var page = filter.Page < 1 ? 1 : filter.Page;
            var size = filter.PageSize is < 1 or > 200 ? 10 : filter.PageSize;

            var total = await q.CountAsync();
            var items = await q.Skip((page - 1) * size).Take(size)
                               .Select(a => Project(a))
                               .ToListAsync();

            return new PagedResult<AttendanceReadDto>
            {
                Page = page,
                PageSize = size,
                TotalCount = total,
                Items = items
            };
        }

        public async Task<IReadOnlyList<AttendanceReadDto>> GetByStudentAsync(Guid studentId, DateTime? fromUtc, DateTime? toUtc)
        {
            var q = Visible(_db.AttendanceRecords.AsNoTracking()
                        .Include(a => a.Student).Include(a => a.Course))
                    .Where(a => a.StudentId == studentId);

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                          .Select(a => Project(a))
                          .ToListAsync();
        }

        public async Task<IReadOnlyList<AttendanceReadDto>> GetByCourseAsync(Guid courseId, DateTime? fromUtc, DateTime? toUtc)
        {
            var q = Visible(_db.AttendanceRecords.AsNoTracking()
                        .Include(a => a.Student).Include(a => a.Course))
                    .Where(a => a.CourseId == courseId);

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                          .Select(a => Project(a))
                          .ToListAsync();
        }

        public async Task<IReadOnlyList<AttendanceReadDto>> GetMyAttendanceAsync(DateTime? fromUtc, DateTime? toUtc)
        {
            if (!_user.IsInRole(Roles.Student)) return Array.Empty<AttendanceReadDto>();

            var uid = _user.UserId;
            var q = _db.AttendanceRecords.AsNoTracking()
                    .Include(a => a.Student).Include(a => a.Course)
                    .Where(a => a.Student.AppUserId == uid);

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                          .Select(a => Project(a))
                          .ToListAsync();
        }

        public async Task<IReadOnlyList<AttendanceReadDto>> GetMyChildrenAttendanceAsync(DateTime? fromUtc, DateTime? toUtc)
        {
            if (!_user.IsInRole(Roles.Parent)) return Array.Empty<AttendanceReadDto>();

            var uid = _user.UserId;
            var pid = await _db.Parents.Where(p => p.AppUserId == uid).Select(p => p.Id).FirstOrDefaultAsync();
            if (pid == Guid.Empty) return Array.Empty<AttendanceReadDto>();

            var childIds = _db.StudentParents.Where(sp => sp.ParentId == pid).Select(sp => sp.StudentId);

            var q = _db.AttendanceRecords.AsNoTracking()
                    .Include(a => a.Student).Include(a => a.Course)
                    .Where(a => childIds.Contains(a.StudentId));

            if (fromUtc.HasValue) q = q.Where(a => a.DateUtc >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(a => a.DateUtc <= toUtc.Value);

            return await q.OrderByDescending(a => a.DateUtc)
                          .Select(a => Project(a))
                          .ToListAsync();
        }
    }
}
