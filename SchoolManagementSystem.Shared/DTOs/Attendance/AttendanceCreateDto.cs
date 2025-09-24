using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Attendance
{
    public sealed class AttendanceCreateDto
    {
        [Required] public Guid StudentId { get; set; }
        [Required] public Guid CourseId { get; set; }

        /// <summary>Present | Absent | Late</summary>
        [Required, MaxLength(16)]
        public string Status { get; set; } = AttendanceStatus.Present;

        /// <summary>UTC date (yyyy-MM-dd or full instant). If omitted, server uses UtcNow.</summary>
        public DateTime? DateUtc { get; set; }
    }
}
