using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Students
{
    public sealed class StudentAttendanceReadDto
    {
        public Guid AttendanceId { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Present/Absent/Late
        public DateTime DateUtc { get; set; }
    }
}
