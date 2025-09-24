using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Courses;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface ICourseService
    {
        // Commands
        Task<Guid> CreateAsync(CourseCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, CourseUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        Task AssignTeacherAsync(Guid id, Guid? teacherId, string performedByUserId);

        // Queries
        Task<CourseReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<CourseReadDto>> SearchAsync(CourseFilter filter);
        Task<IReadOnlyList<CourseStudentReadDto>> GetStudentsAsync(Guid courseId);

        // “My” endpoints
        Task<PagedResult<CourseReadDto>> GetMyTeachingCoursesAsync(int page, int pageSize);
        Task<PagedResult<CourseReadDto>> GetMyEnrolledCoursesAsync(int page, int pageSize);
    }
}
