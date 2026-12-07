namespace DeFirdausPortal.Models
{
    /// <summary>One month's salary for a teacher.</summary>
    public class Salary
    {
        public int      Id            { get; set; }
        public int      TeacherId     { get; set; }
        public decimal  BasicSalary   { get; set; }
        public decimal  Allowances    { get; set; }
        public decimal  Deductions    { get; set; }
        public decimal  NetSalary     { get; set; }
        public string   Month         { get; set; } = string.Empty;
        public string   PaymentStatus { get; set; } = "Pending";
        public DateTime? PaidOn       { get; set; }
        public string   Remarks       { get; set; } = string.Empty;
        public DateTime CreatedAt     { get; set; } = DateTime.UtcNow;
        public string   RecordedBy    { get; set; } = string.Empty;

        public Teacher? Teacher { get; set; }
    }
}
