using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Enrollments
{
    public sealed class EnrollmentFilter
    {
        public Guid? StudentId { get; init; }
        public Guid? CourseId { get; init; }

        [Range(1, int.MaxValue, ErrorMessage = "Page must be >= 1.")]
        public int Page { get; init; } = 1;

        [Range(1, 200, ErrorMessage = "PageSize must be between 1 and 200.")]
        public int PageSize { get; init; } = 10;
    }
}
