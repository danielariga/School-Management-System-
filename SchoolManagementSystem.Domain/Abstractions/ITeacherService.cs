using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Teachers;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface ITeacherService
    {
        // Admin commands
        Task<Guid> CreateAsync(TeacherCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, TeacherUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        // Queries
        Task<TeacherReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<TeacherReadDto>> SearchAsync(TeacherFilter filter);

        // Me (Teacher)
        Task<TeacherReadDto?> GetMyProfileAsync();
        Task<PagedResult<TeacherCourseReadDto>> GetMyCoursesAsync(int page, int pageSize);
        Task UpdateMyProfileAsync(TeacherUpdateDto dto, string performedByUserId);
    }
}
