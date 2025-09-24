using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Infrastructure.Services.Auth;
using SchoolManagementSystem.Shared.DTOs.Auth;
using System.Security.Claims;

namespace SchoolManagementSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly JwtService _jwt;

        public AuthController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            JwtService jwt)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _jwt = jwt;
        }

        // POST /api/auth/register
        [HttpPost("register")]
        [AllowAnonymous]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var email = (dto.Email ?? string.Empty).Trim();
            var role = (dto.Role ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email is required.");
            if (string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Password is required.");
            if (string.IsNullOrWhiteSpace(role))
                return BadRequest("Role is required.");

            if (!await _roleManager.RoleExistsAsync(role))
                return BadRequest($"Role '{role}' does not exist. Seed roles first.");

            var existing = await _userManager.FindByEmailAsync(email);
            if (existing is not null)
                return Conflict("Email already registered.");

            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = dto.FullName,
                EmailConfirmed = true // dev default; flip off when adding email confirmation
            };

            var create = await _userManager.CreateAsync(user, dto.Password);
            if (!create.Succeeded)
                return BadRequest(create.Errors);

            var addRole = await _userManager.AddToRoleAsync(user, role);
            if (!addRole.Succeeded)
                return BadRequest(addRole.Errors);

            return Ok(new
            {
                Message = "User registered successfully.",
                UserId = user.Id,
                Email = user.Email,
                Role = role
            });
        }

        // POST /api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user is null)
                return Unauthorized("Invalid credentials.");

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
            if (!result.Succeeded)
                return Unauthorized("Invalid credentials.");

            var roles = await _userManager.GetRolesAsync(user);
            var (token, expires) = _jwt.GenerateToken(user, roles);

            return Ok(new AuthResponseDto
            {
                Token = token,
                ExpiresAtUtc = expires,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = roles
            });
        }

        // GET /api/auth/me
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Me()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = User.FindFirstValue(ClaimTypes.Email);
            var name = User.Identity?.Name; // ClaimTypes.Name

            var roles = User.Claims
                .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return Ok(new { userId, name, email, roles });
        }
    }
}
