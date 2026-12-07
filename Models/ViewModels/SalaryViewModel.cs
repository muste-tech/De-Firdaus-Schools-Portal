using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>Salary record form for a teacher.</summary>
    public class SalaryViewModel
    {
        public int Id { get; set; }
        [Required] public int StaffId { get; set; }
        [Required][Range(0, double.MaxValue)] public decimal BasicSalary { get; set; }
        [Range(0, double.MaxValue)] public decimal Allowances { get; set; }
        [Range(0, double.MaxValue)] public decimal Deductions { get; set; }
        [Required] public string Month { get; set; } = string.Empty;
        public string  PaymentStatus { get; set; } = "Pending";
        public DateTime? PaidOn      { get; set; }
        public string  Remarks       { get; set; } = string.Empty;
        public string  StaffName     { get; set; } = string.Empty; // display only
    }
}
