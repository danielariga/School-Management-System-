using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Teachers
{
    public sealed class TeacherCourseReadDto
    {
        public Guid CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public int StudentsCount { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
