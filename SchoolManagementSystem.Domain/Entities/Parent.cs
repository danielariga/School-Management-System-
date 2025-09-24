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
    [Index(nameof(Email), IsUnique = true)]
    [Index(nameof(FullName))]
    public class Parent : BaseEntity
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(450)]
        public string? AppUserId { get; set; }
        public AppUser? AppUser { get; set; }

        public ICollection<StudentParent> StudentParents { get; set; } = new List<StudentParent>();
    }
}
