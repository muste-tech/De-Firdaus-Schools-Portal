using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>Staff (teacher) profile form.</summary>
    public class StaffViewModel
    {
        public int    Id          { get; set; }
        [Required] public string FirstName   { get; set; } = string.Empty;
        [Required] public string LastName    { get; set; } = string.Empty;
        public string MiddleName             { get; set; } = string.Empty;
        [Required] public string Gender      { get; set; } = string.Empty;
        [Required] public string Department  { get; set; } = string.Empty;
        [Required] public string Designation { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Address     { get; set; } = string.Empty;
        [Required] public DateTime DateJoined { get; set; }

        // Account fields (for new staff)
        public string? Email    { get; set; }
        public string? Password { get; set; }
    }
}
