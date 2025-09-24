using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SchoolManagementSystem.Shared.Abstractions;

namespace SchoolManagementSystem.Infrastructure.Services.Common
{
    public sealed class UserContext : IUserContext
    {
        private readonly IHttpContextAccessor _http;

        public UserContext(IHttpContextAccessor http) => _http = http;

        private ClaimsPrincipal? Principal => _http.HttpContext?.User;

        public string? UserId =>
            Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        public string? UserEmail =>
            // Prefer Email; fall back to Name if you didn’t add email to the token
            Principal?.FindFirstValue(ClaimTypes.Email) ??
            Principal?.FindFirstValue(ClaimTypes.Name);

        public IReadOnlyCollection<string> Roles =>
            Principal is null
                ? Array.Empty<string>()
                : Principal.Claims
                    .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
                    .Select(c => c.Value)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

        public bool IsInRole(string role) =>
            Principal?.IsInRole(role) ?? false;
    }
}
