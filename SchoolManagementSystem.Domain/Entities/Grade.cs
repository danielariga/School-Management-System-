using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class Grade : BaseEntity
    {
        [Required]
        public Guid StudentId { get; set; }

        [Required]
        public Guid CourseId { get; set; }

        // 0..100 typical; adjust as needed
        [Range(0, 100)]
        [Precision(5, 2)] // e.g., 2 decimals
        public decimal Value { get; set; }
        [MaxLength(200)]
        public string? Comment { get; set; }

        [Required]
        public DateTime AwardedAtUtc { get; set; } = DateTime.UtcNow;

        public Student Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
    }
}
