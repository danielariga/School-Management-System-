using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Students;

namespace SchoolManagementSystem.Domain.Abstractions
{
    public interface IStudentService
    {
        // Commands (Admin only by default)
        Task<Guid> CreateAsync(StudentCreateDto dto, string performedByUserId);
        Task UpdateAsync(Guid id, StudentUpdateDto dto, string performedByUserId);
        Task DeleteAsync(Guid id, string performedByUserId);

        // Queries (role-filtered)
        Task<StudentReadDto?> GetByIdAsync(Guid id);
        Task<PagedResult<StudentReadDto>> SearchAsync(StudentFilter filter);

        // Per-student related reads (role-filtered)
        Task<IReadOnlyList<StudentCourseReadDto>> GetCoursesAsync(Guid studentId);
        Task<IReadOnlyList<StudentGradeReadDto>> GetGradesAsync(Guid studentId);
        Task<IReadOnlyList<StudentAttendanceReadDto>> GetAttendanceAsync(Guid studentId, DateTime? fromUtc, DateTime? toUtc);

        // “My” endpoints (for Student/Parent)
        Task<StudentReadDto?> GetMyProfileAsync();
        Task<IReadOnlyList<StudentCourseReadDto>> GetMyCoursesAsync();
        Task<IReadOnlyList<StudentGradeReadDto>> GetMyGradesAsync();
        Task<IReadOnlyList<StudentAttendanceReadDto>> GetMyAttendanceAsync(DateTime? fromUtc, DateTime? toUtc);
    }
}
