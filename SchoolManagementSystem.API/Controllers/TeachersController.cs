using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Teachers;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public sealed class TeachersController : ControllerBase
    {
        private readonly ITeacherService _svc;

        public TeachersController(ITeacherService svc) => _svc = svc;

        // ---------- Admin endpoints ----------

        /// <summary>Search teachers (Admin only).</summary>
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(PagedResult<TeacherReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TeacherReadDto>>> Search([FromQuery] TeacherFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        /// <summary>Get a teacher by id (Admin only).</summary>
        [HttpGet("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(TeacherReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TeacherReadDto>> GetById(Guid id)
        {
            var t = await _svc.GetByIdAsync(id);
            return t is null ? NotFound() : Ok(t);
        }

        /// <summary>Create a teacher profile (Admin only).</summary>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<object>> Create([FromBody] TeacherCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Update a teacher profile (Admin only).</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(Guid id, [FromBody] TeacherUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        /// <summary>Delete a teacher (Admin only).</summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.DeleteAsync(id, who);
            return NoContent();
        }

        // ---------- Me (Teacher) ----------

        /// <summary>Get my teacher profile.</summary>
        [HttpGet("me")]
        [Authorize(Roles = Roles.Teacher)]
        [ProducesResponseType(typeof(TeacherReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TeacherReadDto>> Me()
        {
            var t = await _svc.GetMyProfileAsync();
            return t is null ? NotFound() : Ok(t);
        }

        /// <summary>Update my teacher profile.</summary>
        [HttpPut("me")]
        [Authorize(Roles = Roles.Teacher)]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateMe([FromBody] TeacherUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateMyProfileAsync(dto, who);
            return NoContent();
        }

        /// <summary>List my teaching courses (paged).</summary>
        [HttpGet("me/courses")]
        [Authorize(Roles = Roles.Teacher)]
        [ProducesResponseType(typeof(PagedResult<TeacherCourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TeacherCourseReadDto>>> MyCourses(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
            => Ok(await _svc.GetMyCoursesAsync(page, pageSize));
    }
}
