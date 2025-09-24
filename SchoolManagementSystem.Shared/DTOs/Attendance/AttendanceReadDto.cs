using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Attendance
{
    public sealed class AttendanceReadDto
    {
        public Guid Id { get; set; }
        public Guid StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;

        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;

        public string Status { get; set; } = AttendanceStatus.Present;
        public DateTime DateUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
