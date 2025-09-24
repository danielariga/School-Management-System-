using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Courses
{
    public sealed class CourseUpdateDto
    {
        [Required, StringLength(150, MinimumLength = 2,
            ErrorMessage = "Title must be between 2 and 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 10, ErrorMessage = "CreditHours must be between 1 and 10.")]
        public int CreditHours { get; set; } = 3;

        // Optional reassignment (null = unassign)
        public Guid? TeacherId { get; set; }
    }
}
