using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Models
{
    /// <summary>Portal login account for every role. Profile data hangs off Student/Teacher.</summary>
    public class ApplicationUser : IdentityUser
    {
        public string  FullName     { get; set; } = string.Empty;
        public string  Role         { get; set; } = string.Empty;
        public bool    IsActive     { get; set; } = true;
        /// <summary>True when the account was created with a generated/default password and
        /// must be changed at first sign-in before the portal can be used.</summary>
        public bool    MustChangePassword { get; set; }
        public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
        public string? ProfilePhoto { get; set; }

        public Student? StudentProfile { get; set; }
        public Teacher? TeacherProfile { get; set; }
    }
}
