using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Parents;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface IParentService
    {
        // Admin commands
        Task<Guid> CreateAsync(ParentCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, ParentUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        // Linking children (Admin only)
        Task LinkChildAsync(ParentLinkChildDto dto, string performedByUserId);
        Task UnlinkChildAsync(ParentUnlinkChildDto dto, string performedByUserId);

        // Queries (Admin visibility or parent self)
        Task<ParentReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<ParentReadDto>> SearchAsync(ParentFilter filter);

        // "Me" (Parent)
        Task<ParentReadDto?> GetMyProfileAsync();
        Task<IReadOnlyList<ParentChildReadDto>> GetMyChildrenAsync();

        Task<IReadOnlyList<ParentChildCourseReadDto>> GetMyChildrenCoursesAsync();
        Task<IReadOnlyList<ParentChildGradeReadDto>> GetMyChildrenGradesAsync();
        Task<IReadOnlyList<ParentChildAttendanceReadDto>> GetMyChildrenAttendanceAsync(DateTime? fromUtc, DateTime? toUtc);

        // Admin versions for a specific parent id
        Task<IReadOnlyList<ParentChildReadDto>> GetChildrenAsync(Guid parentId);
        Task<IReadOnlyList<ParentChildCourseReadDto>> GetChildrenCoursesAsync(Guid parentId);
        Task<IReadOnlyList<ParentChildGradeReadDto>> GetChildrenGradesAsync(Guid parentId);
        Task<IReadOnlyList<ParentChildAttendanceReadDto>> GetChildrenAttendanceAsync(Guid parentId, DateTime? fromUtc, DateTime? toUtc);
    }
}
