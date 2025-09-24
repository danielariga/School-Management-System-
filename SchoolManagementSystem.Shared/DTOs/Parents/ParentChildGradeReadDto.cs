using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Parents
{
    public sealed class ParentChildGradeReadDto
    {
        public Guid GradeId { get; set; }
        public Guid StudentId { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public string? Comment { get; set; }
        public DateTime AwardedAtUtc { get; set; }
    }
}
