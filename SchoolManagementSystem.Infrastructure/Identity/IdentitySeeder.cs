using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Entities;
using System.Linq;

namespace SchoolManagementSystem.Infrastructure.Identity
{
    public static class IdentitySeeder
    {
        // If you have a Roles constants class, prefer that.
        public static readonly string[] Roles = { "Admin", "Teacher", "Student", "Parent" };

        public static async Task EnsureSeededAsync(IServiceProvider services, IConfiguration config)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            // Seed roles (idempotent)
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var r = await roleManager.CreateAsync(new IdentityRole(role));
                    if (r.Succeeded)
                        logger.LogInformation("Created role {Role}.", role);
                    else
                        logger.LogWarning("Failed to create role {Role}: {Errors}", role, string.Join(", ", r.Errors.Select(e => e.Description)));
                }
                else
                {
                    logger.LogDebug("Role {Role} already exists.", role);
                }
            }

            // Admin (optional via config)
            var email = (config["SeedAdmin:Email"] ?? string.Empty).Trim();
            var password = config["SeedAdmin:Password"];
            var fullName = (config["SeedAdmin:FullName"] ?? "System Admin").Trim();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogInformation("SeedAdmin not configured. Skipping admin user seeding.");
                return;
            }

            var existing = await userManager.FindByEmailAsync(email);
            if (existing is not null)
            {
                logger.LogInformation("Admin user {Email} already exists.", email);
                return;
            }

            var admin = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var create = await userManager.CreateAsync(admin, password);
            if (!create.Succeeded)
            {
                logger.LogError("Failed to create admin user {Email}: {Errors}", email, string.Join(", ", create.Errors.Select(e => e.Description)));
                return;
            }

            var addRole = await userManager.AddToRoleAsync(admin, "Admin");
            if (addRole.Succeeded)
                logger.LogInformation("Admin user {Email} created and assigned to Admin role.", email);
            else
                logger.LogWarning("Admin user {Email} created but role assignment failed: {Errors}", email, string.Join(", ", addRole.Errors.Select(e => e.Description)));
        }
    }
}
