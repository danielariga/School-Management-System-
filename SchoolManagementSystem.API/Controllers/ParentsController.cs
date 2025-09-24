using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Abstractions;
using SchoolManagementSystem.Shared.Constants;
using SchoolManagementSystem.Shared.DTOs.Common;
using SchoolManagementSystem.Shared.DTOs.Parents;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public sealed class ParentsController : ControllerBase
    {
        private readonly IParentService _svc;
        public ParentsController(IParentService svc) => _svc = svc;

        // -------- Admin: CRUD --------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<PagedResult<ParentReadDto>>> Search([FromQuery] ParentFilter filter)
            => Ok(await _svc.SearchAsync(filter));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ParentReadDto>> GetById(Guid id)
        {
            var item = await _svc.GetByIdAsync(id);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<object>> Create([FromBody] ParentCreateDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            var id = await _svc.CreateAsync(dto, who);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Update(Guid id, [FromBody] ParentUpdateDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UpdateAsync(id, dto, who);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.DeleteAsync(id, who);
            return NoContent();
        }

        // -------- Admin: link/unlink children --------
        [HttpPost("link-child")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> LinkChild([FromBody] ParentLinkChildDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.LinkChildAsync(dto, who);
            return NoContent();
        }

        [HttpPost("unlink-child")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> UnlinkChild([FromBody] ParentUnlinkChildDto dto)
        {
            var who = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
            await _svc.UnlinkChildAsync(dto, who);
            return NoContent();
        }

        // -------- Admin: children data for any parent --------
        [HttpGet("{id:guid}/children")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<IReadOnlyList<ParentChildReadDto>>> GetChildren(Guid id)
            => Ok(await _svc.GetChildrenAsync(id));

        [HttpGet("{id:guid}/children/courses")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<IReadOnlyList<ParentChildCourseReadDto>>> GetChildrenCourses(Guid id)
            => Ok(await _svc.GetChildrenCoursesAsync(id));

        [HttpGet("{id:guid}/children/grades")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<IReadOnlyList<ParentChildGradeReadDto>>> GetChildrenGrades(Guid id)
            => Ok(await _svc.GetChildrenGradesAsync(id));

        [HttpGet("{id:guid}/children/attendance")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<IReadOnlyList<ParentChildAttendanceReadDto>>> GetChildrenAttendance(Guid id, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetChildrenAttendanceAsync(id, fromUtc, toUtc));

        // -------- Parent: "me" endpoints --------
        [HttpGet("me/profile")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<ParentReadDto?>> MyProfile()
            => Ok(await _svc.GetMyProfileAsync());

        [HttpGet("me/children")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<IReadOnlyList<ParentChildReadDto>>> MyChildren()
            => Ok(await _svc.GetMyChildrenAsync());

        [HttpGet("me/children/courses")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<IReadOnlyList<ParentChildCourseReadDto>>> MyChildrenCourses()
            => Ok(await _svc.GetMyChildrenCoursesAsync());

        [HttpGet("me/children/grades")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<IReadOnlyList<ParentChildGradeReadDto>>> MyChildrenGrades()
            => Ok(await _svc.GetMyChildrenGradesAsync());

        [HttpGet("me/children/attendance")]
        [Authorize(Roles = Roles.Parent)]
        public async Task<ActionResult<IReadOnlyList<ParentChildAttendanceReadDto>>> MyChildrenAttendance([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc)
            => Ok(await _svc.GetMyChildrenAttendanceAsync(fromUtc, toUtc));
    }
}
