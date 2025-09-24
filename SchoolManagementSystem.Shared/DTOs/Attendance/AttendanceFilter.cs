using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Attendance
{
    public sealed class AttendanceFilter
    {
        public Guid? StudentId { get; init; }
        public Guid? CourseId { get; init; }
        public string? Status { get; init; } // Present|Absent|Late (optional)
        public DateTime? FromUtc { get; init; }
        public DateTime? ToUtc { get; init; }

        // paging/sorting
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 10;
        /// <summary>date|createdat</summary>
        public string? SortBy { get; init; } = "date";
        /// <summary>asc|desc</summary>
        public string? SortDir { get; init; } = "desc";
    }
}
