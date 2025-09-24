using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.DTOs.Parents
{
    public sealed class ParentUnlinkChildDto
    {
        [Required]
        public Guid ParentId { get; set; }

        [Required]
        public Guid StudentId { get; set; }
    }
}
