using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>School expense entry form.</summary>
    public class ExpenseViewModel
    {
        public int Id { get; set; }
        [Required] public string Title    { get; set; } = string.Empty;
        [Required] public string Category { get; set; } = string.Empty;
        [Required][Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
        [Required] public DateTime ExpenseDate { get; set; }
        public string PaidTo     { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = string.Empty;
        public string Remarks    { get; set; } = string.Empty;
    }
}
