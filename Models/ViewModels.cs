using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    // ── Login ────────────────────────────────────────────────────────
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        [Required(ErrorMessage = "Please select a role")]
        public string Role { get; set; } = string.Empty;
    }

    // ── Create User (Admin) ──────────────────────────────────────────
    public class CreateUserViewModel
    {
        [Required] public string FullName    { get; set; } = string.Empty;
        [Required][EmailAddress] public string Email { get; set; } = string.Empty;
        [Required] public string Role        { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Compare("Password", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }
    }

    // ── Change Password ──────────────────────────────────────────────
    public class ChangePasswordViewModel
    {
        [Required][DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    // ── Student Form ─────────────────────────────────────────────────
    public class StudentViewModel
    {
        public int    Id          { get; set; }
        [Required] public string FirstName   { get; set; } = string.Empty;
        [Required] public string LastName    { get; set; } = string.Empty;
        public string MiddleName  { get; set; } = string.Empty;
        [Required] public string Gender      { get; set; } = string.Empty;
        [Required] public DateTime DateOfBirth { get; set; }
        public string Address     { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        [Required] public string ParentName  { get; set; } = string.Empty;
        [Required] public string ParentPhone { get; set; } = string.Empty;
        [Required] public string ClassName   { get; set; } = string.Empty;
        public string Section     { get; set; } = string.Empty;
        [Required] public string Session     { get; set; } = string.Empty;

        // Account fields (for new student)
        public string? Email    { get; set; }
        public string? Password { get; set; }
    }

    // ── Staff Form ───────────────────────────────────────────────────
    public class StaffViewModel
    {
        public int    Id          { get; set; }
        [Required] public string FirstName   { get; set; } = string.Empty;
        [Required] public string LastName    { get; set; } = string.Empty;
        public string MiddleName  { get; set; } = string.Empty;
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

    // ── Salary Form ──────────────────────────────────────────────────
    public class SalaryViewModel
    {
        public int     Id            { get; set; }
        [Required] public int StaffId { get; set; }
        [Required][Range(0, double.MaxValue)] public decimal BasicSalary { get; set; }
        [Range(0, double.MaxValue)] public decimal Allowances  { get; set; }
        [Range(0, double.MaxValue)] public decimal Deductions  { get; set; }
        [Required] public string Month  { get; set; } = string.Empty;
        public string PaymentStatus     { get; set; } = "Pending";
        public DateTime? PaidOn         { get; set; }
        public string Remarks           { get; set; } = string.Empty;
        public string StaffName         { get; set; } = string.Empty; // display only
    }

    // ── Payment Form ─────────────────────────────────────────────────
    public class PaymentViewModel
    {
        public int     Id            { get; set; }
        [Required] public int StudentId { get; set; }
        [Required] public string PaymentType   { get; set; } = string.Empty;
        [Required][Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
        [Required] public string PaymentMethod { get; set; } = string.Empty;
        [Required] public string Term          { get; set; } = string.Empty;
        [Required] public string Session       { get; set; } = string.Empty;
        public string Status    { get; set; } = "Paid";
        public string Remarks   { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty; // display only
    }

    // ── Expense Form ─────────────────────────────────────────────────
    public class ExpenseViewModel
    {
        public int     Id          { get; set; }
        [Required] public string Title    { get; set; } = string.Empty;
        [Required] public string Category { get; set; } = string.Empty;
        [Required][Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
        [Required] public DateTime ExpenseDate { get; set; }
        public string PaidTo    { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = string.Empty;
        public string Remarks   { get; set; } = string.Empty;
    }
}
