using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Parents
{
    public sealed class ParentChildAttendanceReadDto
    {
        public Guid AttendanceId { get; set; }
        public Guid StudentId { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string Status { get; set; } = "Present";
        public DateTime DateUtc { get; set; }
    }
}
