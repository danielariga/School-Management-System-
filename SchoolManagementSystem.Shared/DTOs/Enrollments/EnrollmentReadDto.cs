using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Enrollments
{
    public sealed class EnrollmentReadDto
    {
        public Guid StudentId { get; set; }

        [Required, StringLength(100)]
        public string StudentName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string StudentEmail { get; set; } = string.Empty;

        public Guid CourseId { get; set; }

        [Required, StringLength(150)]
        public string CourseTitle { get; set; } = string.Empty;

        [Required, DataType(DataType.DateTime)]
        public DateTime EnrolledAtUtc { get; set; }
    }
}
