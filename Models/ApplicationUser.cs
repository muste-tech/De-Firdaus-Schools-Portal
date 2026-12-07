using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Models
{
    /// <summary>Portal login account for every role. Profile data hangs off Student/Teacher.</summary>
    public class ApplicationUser : IdentityUser
    {
        public string  FullName     { get; set; } = string.Empty;
        public string  Role         { get; set; } = string.Empty;
        public bool    IsActive     { get; set; } = true;
        public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
        public string? ProfilePhoto { get; set; }

        public Student? StudentProfile { get; set; }
        public Teacher? TeacherProfile { get; set; }
    }
}
