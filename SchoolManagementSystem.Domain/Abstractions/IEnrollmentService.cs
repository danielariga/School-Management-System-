using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Enrollments;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface IEnrollmentService
    {
        // Commands
        Task EnrollAsync(EnrollStudentDto dto, string performedByUserId);
        Task UnenrollAsync(UnenrollStudentDto dto, string performedByUserId);

        // Queries
        Task<PagedResult<EnrollmentReadDto>> SearchAsync(EnrollmentFilter filter);
        Task<IReadOnlyList<EnrollmentReadDto>> GetByCourseAsync(Guid courseId);
        Task<IReadOnlyList<EnrollmentReadDto>> GetByStudentAsync(Guid studentId);

        // “My” queries
        Task<IReadOnlyList<EnrollmentReadDto>> GetMyEnrollmentsAsync();
    }
}
