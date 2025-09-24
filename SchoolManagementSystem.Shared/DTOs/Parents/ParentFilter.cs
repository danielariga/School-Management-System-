using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Parents
{
    public sealed class ParentFilter
    {
        public string? Query { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 10;
        // name | email | created
        public string? SortBy { get; init; } = "created";
        public string? SortDir { get; init; } = "desc";
    }

}
