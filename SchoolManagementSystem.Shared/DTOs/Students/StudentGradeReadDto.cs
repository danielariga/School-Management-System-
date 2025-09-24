using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Students
{
    public sealed class StudentGradeReadDto
    {
        public Guid GradeId { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public DateTime AwardedAtUtc { get; set; }
    }
}
