using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Grades;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface IGradeService
    {
        // Commands (Admin or Teacher who owns the course)
        Task<Guid> CreateAsync(GradeCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, GradeUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        // Queries
        Task<GradeReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<GradeReadDto>> SearchAsync(GradeFilter filter);

        // Convenience
        Task<IReadOnlyList<GradeReadDto>> GetByStudentAsync(Guid studentId);
        Task<IReadOnlyList<GradeReadDto>> GetByCourseAsync(Guid courseId);

        // Me
        Task<IReadOnlyList<GradeReadDto>> GetMyGradesAsync();
        Task<IReadOnlyList<GradeReadDto>> GetMyChildGradesAsync(); // for Parents (union of children)
    }
}
