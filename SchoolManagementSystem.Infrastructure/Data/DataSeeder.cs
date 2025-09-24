using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Domain.Entities;

namespace SchoolManagementSystem.Infrastructure.Data
{
    public static class DataSeeder
    {
        public static async Task EnsureSeededAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("DataSeeder");
            var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();

            // ---- Teacher ----
            var teacherEmail = "demo.teacher@example.com";
            var teacher = await db.Teachers.FirstOrDefaultAsync(t => t.Email == teacherEmail);
            if (teacher is null)
            {
                teacher = new Teacher
                {
                    FullName = "Demo Teacher",
                    Email = teacherEmail
                    // AppUserId = ... (optional: if you create an Identity user for this teacher)
                };
                db.Teachers.Add(teacher);
                logger.LogInformation("Seeded demo Teacher {Email}.", teacherEmail);
            }

            // ---- Course ----
            var courseTitle = "Intro to Programming";
            var course = await db.Courses.FirstOrDefaultAsync(c => c.Title == courseTitle);
            if (course is null)
            {
                course = new Course
                {
                    Title = courseTitle,
                    CreditHours = 3,
                    Teacher = teacher  // nullable; will SetNull on teacher delete
                };
                db.Courses.Add(course);
                logger.LogInformation("Seeded demo Course {Title}.", courseTitle);
            }

            // ---- Student ----
            var studentEmail = "john.student@example.com";
            var student = await db.Students.FirstOrDefaultAsync(s => s.Email == studentEmail);
            if (student is null)
            {
                student = new Student
                {
                    FullName = "John Student",
                    Email = studentEmail,
                    DateOfBirth = new DateTime(2008, 5, 12)
                    // AppUserId = ... (optional: if you create an Identity user for this student)
                };
                db.Students.Add(student);
                logger.LogInformation("Seeded demo Student {Email}.", studentEmail);
            }

            // ---- Parent ----
            var parentEmail = "paula.parent@example.com";
            var parent = await db.Parents.FirstOrDefaultAsync(p => p.Email == parentEmail);
            if (parent is null)
            {
                parent = new Parent
                {
                    FullName = "Paula Parent",
                    Email = parentEmail
                    // AppUserId = ... (optional: if you create an Identity user for this parent)
                };
                db.Parents.Add(parent);
                logger.LogInformation("Seeded demo Parent {Email}.", parentEmail);
            }

            // ---- StudentParent link ----
            var studentParentExists = await db.StudentParents
                .AnyAsync(sp => sp.StudentId == student.Id && sp.ParentId == parent.Id);

            if (!studentParentExists)
            {
                db.StudentParents.Add(new StudentParent
                {
                    StudentId = student.Id,
                    ParentId = parent.Id
                });
                logger.LogInformation("Linked Parent -> Student.");
            }

            // ---- Enrollment ----
            var enrollmentExists = await db.Enrollments
                .AnyAsync(e => e.StudentId == student.Id && e.CourseId == course.Id);

            if (!enrollmentExists)
            {
                db.Enrollments.Add(new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = course.Id,
                    EnrolledAtUtc = DateTime.UtcNow
                });
                logger.LogInformation("Enrolled Student in Course.");
            }

            // ---- Grade ----
            var gradeExists = await db.Grades
                .AnyAsync(g => g.StudentId == student.Id && g.CourseId == course.Id);

            if (!gradeExists)
            {
                db.Grades.Add(new Grade
                {
                    StudentId = student.Id,
                    CourseId = course.Id,
                    Value = 88.5m,
                    AwardedAtUtc = DateTime.UtcNow,
                    Comment = "Good progress"
                });
                logger.LogInformation("Added Grade for Student.");
            }

            // ---- Attendance ----
            var today = DateTime.UtcNow.Date;
            var attendanceExists = await db.AttendanceRecords
                .AnyAsync(a => a.StudentId == student.Id && a.CourseId == course.Id && a.DateUtc.Date == today);

            if (!attendanceExists)
            {
                db.AttendanceRecords.Add(new Attendance
                {
                    StudentId = student.Id,
                    CourseId = course.Id,
                    Status = "Present",
                    DateUtc = DateTime.UtcNow
                });
                logger.LogInformation("Added Attendance for Student (Present).");
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Demo data seeding complete.");
        }
    }
}
