using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Attendance
{
    public sealed class AttendanceUpdateDto
    {
        /// <summary>Present | Absent | Late</summary>
        [Required, MaxLength(16)]
        public string Status { get; set; } = AttendanceStatus.Present;

        /// <summary>UTC date (optional)</summary>
        public DateTime? DateUtc { get; set; }
    }

}
