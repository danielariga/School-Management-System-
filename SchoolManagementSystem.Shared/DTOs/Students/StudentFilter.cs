using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Students
{
    public sealed class StudentFilter
    {
        public string? Query { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 10;
        public string? SortBy { get; init; } = "CreatedAt"; // FullName|Email|CreatedAt
        public string? SortDir { get; init; } = "desc";     // asc|desc
    }
}
