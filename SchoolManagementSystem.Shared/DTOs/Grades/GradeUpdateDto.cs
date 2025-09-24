using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Grades
{
    public sealed class GradeUpdateDto
    {
        [Range(0, 100)] public decimal Value { get; set; }
        [StringLength(200)] public string? Comment { get; set; }
        public DateTime? AwardedAtUtc { get; set; }
    }
}
