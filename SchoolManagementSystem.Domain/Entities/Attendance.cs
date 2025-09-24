using SchoolManagementSystem.Domain.Common;
using SchoolManagementSystem.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class Attendance : BaseEntity
    {
        [Required]
        public Guid StudentId { get; set; }

        [Required]
        public Guid CourseId { get; set; }

        // Keep as string for now; restrict via regex & length
        [Required, MaxLength(16)]
        [RegularExpression("Present|Absent|Late", ErrorMessage = "Status must be Present, Absent, or Late.")]
        public string Status { get; set; } = "Present";

        [Required]
        public DateTime DateUtc { get; set; } = DateTime.UtcNow;

        public Student Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
    }
}
