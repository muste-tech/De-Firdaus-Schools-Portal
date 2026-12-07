namespace DeFirdausPortal.Models
{
    /// <summary>The roles available in the portal. Also used for [Authorize] attributes.</summary>
    public static class Roles
    {
        public const string Admin      = "Admin";
        public const string Proprietor = "Proprietor";
        public const string Secretary  = "Secretary";
        public const string Teacher    = "Teacher";
        public const string Student    = "Student";
        public const string Parent     = "Parent";

        /// <summary>Accounts that may only ever exist once in the school.</summary>
        public static readonly string[] Singletons = { Admin, Proprietor, Secretary };

        /// <summary>Accounts staff may create and delete freely.</summary>
        public static readonly string[] Repeatable = { Teacher, Student };
    }
}
