using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SchoolManagementSystem.Shared.Abstractions
{
    public interface IUserContext
    {
        string? UserId { get; }             // AppUser.Id (string)
        string? UserEmail { get; }
        IReadOnlyCollection<string> Roles { get; }
        bool IsInRole(string role);
    }
}
