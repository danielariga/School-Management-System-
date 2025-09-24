using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Attendance;
using SchoolManagementSystem.Shared.DTOs.Common;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public sealed class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _svc;
        public AttendanceController(IAttendanceService svc) => _svc = svc;

        // ----- Commands (Admin / Teacher who owns course) -----
        [HttpPost]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        public async Task<ActionResult<object>> Create([FromBody] AttendanceCreateDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] AttendanceUpdateDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Teacher}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.DeleteAsync(id, who);
            return NoContent();
        }

        // ----- Queries -----
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<AttendanceReadDto>> GetById(Guid id)
        {
            var a = await _svc.GetByIdAsync(id);
            return a is null ? NotFound() : Ok(a);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<AttendanceReadDto>>> Search([FromQuery] AttendanceFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        [HttpGet("by-student/{studentId:guid}")]
        public async Task<ActionResult<IReadOnlyList<AttendanceReadDto>>> ByStudent(
            Guid studentId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetByStudentAsync(studentId, fromUtc, toUtc));

        [HttpGet("by-course/{courseId:guid}")]
        public async Task<ActionResult<IReadOnlyList<AttendanceReadDto>>> ByCourse(
            Guid courseId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetByCourseAsync(courseId, fromUtc, toUtc));

        // Me
        [HttpGet("me")]
        [Authorize(Roles = Roles.Student)]
        public async Task<ActionResult<IReadOnlyList<AttendanceReadDto>>> MyAttendance(
            [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetMyAttendanceAsync(fromUtc, toUtc));

        [HttpGet("children")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<IReadOnlyList<AttendanceReadDto>>> MyChildrenAttendance(
            [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetMyChildrenAttendanceAsync(fromUtc, toUtc));
    }
}
