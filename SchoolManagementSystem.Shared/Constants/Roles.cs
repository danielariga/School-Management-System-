using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

    namespace SchoolManagementSystem.Shared.Constants
    {
        public static class Roles
        {
            public const string Admin = "Admin";
            public const string Teacher = "Teacher";
            public const string Student = "Student";
            public const string Parent = "Parent";

            public const string All = $"{Admin},{Teacher},{Student},{Parent}";
            public const string Staff = $"{Admin},{Teacher}";
            public const string CanWriteStudents = Admin; // change to $"{Admin},{Teacher}" if you want teachers to write
        }
    }


