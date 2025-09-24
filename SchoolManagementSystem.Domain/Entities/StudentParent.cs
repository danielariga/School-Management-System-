using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Domain.Entities
{
    public class StudentParent
    {
        [Required]
        public Guid StudentId { get; set; }

        [Required]
        public Guid ParentId { get; set; }

        public Student Student { get; set; } = null!;
        public Parent Parent { get; set; } = null!;
    }
}
