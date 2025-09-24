using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Infrastructure.Data;
using SchoolManagementSystem.Shared.Constants;
using System.Security.Claims;

namespace SchoolManagementSystem.Infrastructure.Authorization
{
    /// <summary>
    /// Resource: a Guid courseId
    /// Success when: user in Admin role OR user is a Teacher AND owns the courseId.
    /// </summary>
    public sealed class CanManageCourseHandler : AuthorizationHandler<CanManageCourseRequirement, Guid>
    {
        private readonly SchoolDbContext _db;

        public CanManageCourseHandler(SchoolDbContext db) => _db = db;

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            CanManageCourseRequirement requirement,
            Guid courseId)
        {
            if (courseId == Guid.Empty)
                return;

            // Admin short-circuit
            if (context.User.IsInRole(Roles.Admin))
            {
                context.Succeed(requirement);
                return;
            }

            // Must be a teacher who owns this course
            if (!context.User.IsInRole(Roles.Teacher))
                return;

            var appUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(appUserId))
                return;

            var teacherId = await _db.Teachers
                .Where(t => t.AppUserId == appUserId)
                .Select(t => t.Id)
                .FirstOrDefaultAsync();

            if (teacherId == Guid.Empty)
                return;

            var owns = await _db.Courses.AnyAsync(c => c.Id == courseId && c.TeacherId == teacherId);
            if (owns)
                context.Succeed(requirement);
        }
    }
}
