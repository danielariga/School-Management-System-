using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Grades;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public sealed class GradesController : ControllerBase
    {
        private readonly IGradeService _svc;
        private readonly IAuthorizationService _authz;

        public GradesController(IGradeService svc, IAuthorizationService authz)
        {
            _svc = svc;
            _authz = authz;
        }

        // ---------- Commands (Admin / Teacher who owns the course) ----------

        /// <summary>Create a grade for a student in a course.</summary>
        [HttpPost]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<object>> Create([FromBody] GradeCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            // Teacher must own the target course
            if (User.IsInRole(Roles.Teacher))
            {
                var check = await _authz.AuthorizeAsync(User, dto.CourseId, Policies.CanManageCourse);
                if (!check.Succeeded) return Forbid();
            }

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Update a grade.</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(Guid id, [FromBody] GradeUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            // If Teacher, verify ownership of the course this grade belongs to
            if (User.IsInRole(Roles.Teacher))
            {
                var existing = await _svc.GetByIdAsync(id);
                if (existing is null) return NotFound();

                var check = await _authz.AuthorizeAsync(User, existing.CourseId, Policies.CanManageCourse);
                if (!check.Succeeded) return Forbid();
            }

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        /// <summary>Delete a grade.</summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            // If Teacher, verify ownership first
            if (User.IsInRole(Roles.Teacher))
            {
                var existing = await _svc.GetByIdAsync(id);
                if (existing is null) return NotFound();

                var check = await _authz.AuthorizeAsync(User, existing.CourseId, Policies.CanManageCourse);
                if (!check.Succeeded) return Forbid();
            }

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.DeleteAsync(id, who);
            return NoContent();
        }

        // ---------- Queries ----------

        /// <summary>Get a grade by id (visibility enforced in service).</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(GradeReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GradeReadDto>> GetById(Guid id)
        {
            var g = await _svc.GetByIdAsync(id);
            return g is null ? NotFound() : Ok(g);
        }

        /// <summary>Search grades with filtering/paging.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<GradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<GradeReadDto>>> Search([FromQuery] GradeFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        /// <summary>List grades for a student.</summary>
        [HttpGet("by-student/{studentId:guid}")]
        [ProducesResponseType(typeof(IReadOnlyList<GradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<GradeReadDto>>> ByStudent(Guid studentId)
            => Ok(await _svc.GetByStudentAsync(studentId));

        /// <summary>List grades for a course.</summary>
        [HttpGet("by-course/{courseId:guid}")]
        [ProducesResponseType(typeof(IReadOnlyList<GradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<GradeReadDto>>> ByCourse(Guid courseId)
            => Ok(await _svc.GetByCourseAsync(courseId));

        /// <summary>My grades (Student).</summary>
        [HttpGet("me")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(IReadOnlyList<GradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<GradeReadDto>>> MyGrades()
            => Ok(await _svc.GetMyGradesAsync());

        /// <summary>My children’s grades (Parent).</summary>
        [HttpGet("children")]
        [Authorize(Roles = Roles.Parent)]
        [ProducesResponseType(typeof(IReadOnlyList<GradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<GradeReadDto>>> MyChildrenGrades()
            => Ok(await _svc.GetMyChildGradesAsync());
    }
}
