using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Enrollments;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public sealed class EnrollmentsController : ControllerBase
    {
        private readonly IEnrollmentService _svc;
        private readonly IAuthorizationService _authz;

        public EnrollmentsController(IEnrollmentService svc, IAuthorizationService authz)
        {
            _svc = svc;
            _authz = authz;
        }

        // ---------- Queries ----------

        /// <summary>Search enrollments (filter by student/course) with paging.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<EnrollmentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<EnrollmentReadDto>>> Search([FromQuery] EnrollmentFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        /// <summary>Get enrollments for a specific course.</summary>
        [HttpGet("by-course/{courseId:guid}")]
        [ProducesResponseType(typeof(IReadOnlyList<EnrollmentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<EnrollmentReadDto>>> GetByCourse(Guid courseId)
            => Ok(await _svc.GetByCourseAsync(courseId));

        /// <summary>Get enrollments for a specific student.</summary>
        [HttpGet("by-student/{studentId:guid}")]
        [ProducesResponseType(typeof(IReadOnlyList<EnrollmentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<EnrollmentReadDto>>> GetByStudent(Guid studentId)
            => Ok(await _svc.GetByStudentAsync(studentId));

        /// <summary>Get my enrollments (Student or Parent).</summary>
        [HttpGet("me")]
        [Authorize(Roles = $"{Roles.Student},{Roles.Parent}")]
        [ProducesResponseType(typeof(IReadOnlyList<EnrollmentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<EnrollmentReadDto>>> GetMine()
            => Ok(await _svc.GetMyEnrollmentsAsync());

        // ---------- Commands ----------

        /// <summary>Enroll a student into a course (Admin/Teacher). Teachers must own the course.</summary>
        [HttpPost]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Enroll([FromBody] EnrollStudentDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            if (User.IsInRole(Roles.Teacher))
            {
                var check = await _authz.AuthorizeAsync(User, dto.CourseId, Policies.CanManageCourse);
                if (!check.Succeeded) return Forbid();
            }

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.EnrollAsync(dto, who);
            return NoContent();
        }

        /// <summary>Unenroll a student from a course (Admin/Teacher). Teachers must own the course.</summary>
        [HttpDelete]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Unenroll([FromBody] UnenrollStudentDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            if (User.IsInRole(Roles.Teacher))
            {
                var check = await _authz.AuthorizeAsync(User, dto.CourseId, Policies.CanManageCourse);
                if (!check.Succeeded) return Forbid();
            }

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UnenrollAsync(dto, who);
            return NoContent();
        }
    }
}
