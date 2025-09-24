using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Parents
{
    public sealed class ParentChildCourseReadDto
    {
        public Guid StudentId { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public Guid? TeacherId { get; set; }
        public string? TeacherName { get; set; }
    }
}
