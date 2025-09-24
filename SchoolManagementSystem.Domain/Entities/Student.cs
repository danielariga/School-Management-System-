using SchoolManagementSystem.Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class Student : BaseEntity
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        public string? PhoneNumber { get; set; }

        public DateTime? DateOfBirth { get; set; }

        // Link to Identity user (optional)
        [MaxLength(450)] // ASP.NET Identity string keys are typically up to 450
        public string? AppUserId { get; set; }
        public AppUser? AppUser { get; set; }

        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Grade> Grades { get; set; } = new List<Grade>();
        public ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();
        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<StudentParent> StudentParents { get; set; } = new List<StudentParent>();
    }
}
