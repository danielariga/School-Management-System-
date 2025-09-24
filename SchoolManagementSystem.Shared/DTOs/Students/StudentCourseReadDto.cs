using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Students
{
    public sealed class StudentCourseReadDto
    {
        public Guid CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public Guid? TeacherId { get; set; }
        public string? TeacherName { get; set; }
    }
}
