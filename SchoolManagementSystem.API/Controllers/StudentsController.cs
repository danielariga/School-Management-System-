using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Students;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // default: must be authenticated; method-level attributes further restrict
    [Produces("application/json")]
    public sealed class StudentsController : ControllerBase
    {
        private readonly IStudentService _svc;

        public StudentsController(IStudentService svc) => _svc = svc;

        // ---------- Search & Get ----------

        /// <summary>Search students with filtering, paging and sorting.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<StudentReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<StudentReadDto>>> Search([FromQuery] StudentFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        /// <summary>Get a student by id (visibility enforced in service).</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(StudentReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<StudentReadDto>> GetById(Guid id)
        {
            var s = await _svc.GetByIdAsync(id);
            return s is null ? NotFound() : Ok(s);
        }

        // ---------- Related: courses/grades/attendance ----------

        /// <summary>Get courses for a student (visibility enforced in service).</summary>
        [HttpGet("{id:guid}/courses")]
        [ProducesResponseType(typeof(IReadOnlyList<StudentCourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<StudentCourseReadDto>>> GetCourses(Guid id)
            => Ok(await _svc.GetCoursesAsync(id));

        /// <summary>Get grades for a student (visibility enforced in service).</summary>
        [HttpGet("{id:guid}/grades")]
        [ProducesResponseType(typeof(IReadOnlyList<StudentGradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<StudentGradeReadDto>>> GetGrades(Guid id)
            => Ok(await _svc.GetGradesAsync(id));

        /// <summary>Get attendance for a student in a date range (visibility enforced in service).</summary>
        [HttpGet("{id:guid}/attendance")]
        [ProducesResponseType(typeof(IReadOnlyList<StudentAttendanceReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IReadOnlyList<StudentAttendanceReadDto>>> GetAttendance(
            Guid id, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
        {
            if (fromUtc.HasValue && toUtc.HasValue && fromUtc > toUtc)
                return BadRequest("fromUtc must be earlier than or equal to toUtc.");

            return Ok(await _svc.GetAttendanceAsync(id, fromUtc, toUtc));
        }

        // ---------- "My" endpoints (for Student) ----------

        /// <summary>Get my profile (Student role).</summary>
        [HttpGet("me/profile")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(StudentReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<StudentReadDto?>> MyProfile()
            => Ok(await _svc.GetMyProfileAsync());

        /// <summary>Get my courses (Student role).</summary>
        [HttpGet("me/courses")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(IReadOnlyList<StudentCourseReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<StudentCourseReadDto>>> MyCourses()
            => Ok(await _svc.GetMyCoursesAsync());

        /// <summary>Get my grades (Student role).</summary>
        [HttpGet("me/grades")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(IReadOnlyList<StudentGradeReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<StudentGradeReadDto>>> MyGrades()
            => Ok(await _svc.GetMyGradesAsync());

        /// <summary>Get my attendance between optional dates (Student role).</summary>
        [HttpGet("me/attendance")]
        [Authorize(Roles = Roles.Student)]
        [ProducesResponseType(typeof(IReadOnlyList<StudentAttendanceReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IReadOnlyList<StudentAttendanceReadDto>>> MyAttendance(
            [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
        {
            if (fromUtc.HasValue && toUtc.HasValue && fromUtc > toUtc)
                return BadRequest("fromUtc must be earlier than or equal to toUtc.");

            return Ok(await _svc.GetMyAttendanceAsync(fromUtc, toUtc));
        }

        // ---------- Commands (Admin or CanWriteStudents) ----------

        /// <summary>Create a student (Admin or CanWriteStudents).</summary>
        [HttpPost]
        [Authorize(Roles = Roles.CanWriteStudents)] // replace with Roles.Admin if you don't have this const
        [Consumes("application/json")]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<object>> Create([FromBody] StudentCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Update a student (Admin or CanWriteStudents).</summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = Roles.CanWriteStudents)] // replace with Roles.Admin if you don't have this const
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(Guid id, [FromBody] StudentUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        /// <summary>Delete a student (Admin only).</summary>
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
