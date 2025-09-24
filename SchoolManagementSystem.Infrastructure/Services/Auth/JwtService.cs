using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SchoolManagementSystem.Domain.Entities;
using SchoolManagementSystem.Shared.Options;

namespace SchoolManagementSystem.Infrastructure.Services.Auth
{
    public sealed class JwtService
    {
        private readonly JwtOptions _opt;
        private readonly SigningCredentials _creds;

        public JwtService(IOptions<JwtOptions> options)
        {
            _opt = options.Value;

            if (string.IsNullOrWhiteSpace(_opt.Key) ||
                string.IsNullOrWhiteSpace(_opt.Issuer) ||
                string.IsNullOrWhiteSpace(_opt.Audience))
            {
                throw new InvalidOperationException("JwtSettings (Key/Issuer/Audience) are missing.");
            }

            // Support Base64 keys as well as plain text
            byte[] keyBytes;
            try
            {
                keyBytes = _opt.Key.Trim().EndsWith("=")
                    ? Convert.FromBase64String(_opt.Key.Trim())
                    : Encoding.UTF8.GetBytes(_opt.Key);
            }
            catch
            {
                keyBytes = Encoding.UTF8.GetBytes(_opt.Key);
            }

            var key = new SymmetricSecurityKey(keyBytes);
            _creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        }

        public (string token, DateTime expiresUtc) GenerateToken(AppUser user, IList<string>? roles)
        {
            var nowUtc = DateTime.UtcNow;
            var expires = nowUtc.AddMinutes(_opt.DurationInMinutes);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim("uid", user.Id), // compact Id claim for clients
                new Claim(ClaimTypes.Name, user.FullName ?? user.UserName ?? user.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(nowUtc).ToString(), ClaimValueTypes.Integer64)
            };

            if (!string.IsNullOrWhiteSpace(user.Email))
                claims.Add(new Claim(ClaimTypes.Email, user.Email));

            if (roles is not null)
            {
                foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(role)) continue;
                    claims.Add(new Claim(ClaimTypes.Role, role));
                    claims.Add(new Claim("role", role));
                }
            }

            var token = new JwtSecurityToken(
                issuer: _opt.Issuer,
                audience: _opt.Audience,
                claims: claims,
                notBefore: nowUtc,
                expires: expires,
                signingCredentials: _creds
            );

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);
            return (jwt, expires);
        }
    }
}
