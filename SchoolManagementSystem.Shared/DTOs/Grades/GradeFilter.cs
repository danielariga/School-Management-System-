using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Grades
{
    public sealed class GradeFilter
    {
        public Guid? StudentId { get; init; }
        public Guid? CourseId { get; init; }

        public DateTime? FromUtc { get; init; }
        public DateTime? ToUtc { get; init; }

        // "value" | "awardedat" | "createdat"
        public string? SortBy { get; init; } = "awardedat";
        public string? SortDir { get; init; } = "desc";

        [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
        [Range(1, 200)] public int PageSize { get; init; } = 10;
    }
}
