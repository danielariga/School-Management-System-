using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class AppUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Role { get; set; } = string.Empty;

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        // OPTIONAL: Navigation properties (for later use)
        // public ICollection<Student> Students { get; set; } = new List<Student>();
        // public ICollection<Teacher> Teachers { get; set; } = new List<Teacher>();
        // public ICollection<Parent> Parents { get; set; } = new List<Parent>();
    }
}
