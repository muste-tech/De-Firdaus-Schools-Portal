using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>Student enrolment form used by the Secretary/Admin.</summary>
    public class StudentViewModel
    {
        public int    Id          { get; set; }
        [Required] public string FirstName  { get; set; } = string.Empty;
        [Required] public string LastName   { get; set; } = string.Empty;
        public string MiddleName            { get; set; } = string.Empty;
        [Required] public string Gender     { get; set; } = string.Empty;
        [Required] public DateTime DateOfBirth { get; set; }
        public string Address     { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        [Required] public string ParentName  { get; set; } = string.Empty;
        [Required] public string ParentPhone { get; set; } = string.Empty;
        [Required] public string ClassName   { get; set; } = string.Empty;
        public string Section               { get; set; } = string.Empty;
        [Required] public string Session     { get; set; } = string.Empty;

        // Account fields (for new student)
        public string? Email    { get; set; }
        public string? Password { get; set; }
    }
}
