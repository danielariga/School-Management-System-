namespace SchoolManagementSystem.Shared.Constants
{
    public static class Policies
    {
        // Resource-based: requires courseId and current user must be Admin OR the course’s teacher
        public const string CanManageCourse = nameof(CanManageCourse);
    }
}
