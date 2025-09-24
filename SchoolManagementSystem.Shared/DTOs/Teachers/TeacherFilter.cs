using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Teachers
{
    public sealed class TeacherFilter
    {
        [StringLength(100)]
        public string? Query { get; init; }       // searches FullName & Email

        public int Page { get; init; } = 1;

        [Range(1, 200)]
        public int PageSize { get; init; } = 10;

        // "fullname" | "email" | "createdat"
        public string? SortBy { get; init; } = "createdat";

        // "asc" | "desc"
        public string? SortDir { get; init; } = "desc";
    }

}
