using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Courses
{
    public sealed class CourseFilter : IValidatableObject
    {
        [StringLength(150)]
        public string? Query { get; init; }

        public Guid? TeacherId { get; init; }

        [Range(1, int.MaxValue)]
        public int Page { get; init; } = 1;

        [Range(1, 200)]
        public int PageSize { get; init; } = 10;

        // string-based sorting (as before)
        // valid values: "Title" | "CreditHours" | "CreatedAt"
        public string? SortBy { get; init; } = "CreatedAt";

        // "asc" | "desc" (case-insensitive)
        public string? SortDir { get; init; } = "desc";

        public IEnumerable<ValidationResult> Validate(ValidationContext _)
        {
            if (TeacherId is Guid g && g == Guid.Empty)
                yield return new ValidationResult("TeacherId cannot be an empty GUID.", new[] { nameof(TeacherId) });

            if (!string.IsNullOrWhiteSpace(SortDir))
            {
                var s = SortDir!.Trim().ToLowerInvariant();
                if (s is not ("asc" or "desc"))
                    yield return new ValidationResult("SortDir must be 'asc' or 'desc'.", new[] { nameof(SortDir) });
            }

            if (!string.IsNullOrWhiteSpace(SortBy))
            {
                var s = SortBy!.Trim().ToLowerInvariant();
                if (s is not ("title" or "credithours" or "createdat"))
                    yield return new ValidationResult("SortBy must be Title, CreditHours, or CreatedAt.", new[] { nameof(SortBy) });
            }
        }
    }
}
