using SchoolManagementSystem.Shared.DTOs.Attendance;
using SchoolManagementSystem.Shared.DTOs.Common;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface IAttendanceService
    {
        // Commands
        Task<Guid> CreateAsync(AttendanceCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, AttendanceUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        // Queries
        Task<AttendanceReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<AttendanceReadDto>> SearchAsync(AttendanceFilter filter);
        Task<IReadOnlyList<AttendanceReadDto>> GetByStudentAsync(Guid studentId, DateTime? fromUtc, DateTime? toUtc);
        Task<IReadOnlyList<AttendanceReadDto>> GetByCourseAsync(Guid courseId, DateTime? fromUtc, DateTime? toUtc);

        // “My” views
        Task<IReadOnlyList<AttendanceReadDto>> GetMyAttendanceAsync(DateTime? fromUtc, DateTime? toUtc);
        Task<IReadOnlyList<AttendanceReadDto>> GetMyChildrenAttendanceAsync(DateTime? fromUtc, DateTime? toUtc);
    }
}
