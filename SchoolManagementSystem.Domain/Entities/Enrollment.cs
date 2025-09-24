using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class Enrollment
    {
        [Required]
        public Guid StudentId { get; set; }

        [Required]
        public Guid CourseId { get; set; }

        [Required]
        public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;

        public Student Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
    }
}
