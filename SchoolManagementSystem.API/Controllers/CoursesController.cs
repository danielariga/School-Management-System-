using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Courses;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // all actions require auth unless overridden
    [Produces("application/json")]
    public sealed class CoursesController : ControllerBase
    {
        private readonly ICourseService _svc;
        private readonly IAuthorizationService _authz;

        public CoursesController(ICourseService svc, IAuthorizationService authz)
        {
            _svc = svc;
            _authz = authz;
        }

        // ---------- Queries ----------

        /// <summary>Search courses with optional filters, paging, and sorting.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<CourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<CourseReadDto>>> Search([FromQuery] CourseFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        /// <summary>Get a course by id (visibility is enforced in service).</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(CourseReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CourseReadDto>> GetById(Guid id)
        {
            var c = await _svc.GetByIdAsync(id);
            return c is null ? NotFound() : Ok(c);
        }

        /// <summary>List students enrolled in a course (visibility enforced in service).</summary>
        [HttpGet("{id:guid}/students")]
        [ProducesResponseType(typeof(IReadOnlyList<CourseStudentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<CourseStudentReadDto>>> GetStudents(Guid id)
            => Ok(await _svc.GetStudentsAsync(id));

        /// <summary>Teacher: list my teaching courses.</summary>
        [HttpGet("me/teaching")]
        [Authorize(Roles = Roles.Teacher)]
        [ProducesResponseType(typeof(PagedResult<CourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<CourseReadDto>>> MyTeaching(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
            => Ok(await _svc.GetMyTeachingCoursesAsync(page, pageSize));

        /// <summary>Student: list my enrolled courses.</summary>
        [HttpGet("me/enrolled")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(PagedResult<CourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<CourseReadDto>>> MyEnrolled(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
            => Ok(await _svc.GetMyEnrolledCoursesAsync(page, pageSize));

        // ---------- Commands ----------

        /// <summary>Create a new course (Admin only).</summary>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<object>> Create([FromBody] CourseCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Update a course (Admin or owning Teacher with policy check).</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(Guid id, [FromBody] CourseUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var result = await _authz.AuthorizeAsync(User, id, Policies.CanManageCourse);
            if (!result.Succeeded) return Forbid();

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        /// <summary>Assign or unassign a teacher to the course (Admin / owning Teacher).</summary>
        /// <remarks>To unassign, pass teacherId=null (omit the query param or set it empty).</remarks>
        [HttpPut("{id:guid}/assign-teacher")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> AssignTeacher(Guid id, [FromQuery] Guid? teacherId)
        {
            var result = await _authz.AuthorizeAsync(User, id, Policies.CanManageCourse);
            if (!result.Succeeded) return Forbid();

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.AssignTeacherAsync(id, teacherId, who);
            return NoContent();
        }

        /// <summary>Delete a course (Admin only).</summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.DeleteAsync(id, who);
            return NoContent();
        }
    }
}
