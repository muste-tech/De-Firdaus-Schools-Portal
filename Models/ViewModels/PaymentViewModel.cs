using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>School fees payment entry form.</summary>
    public class PaymentViewModel
    {
        public int Id { get; set; }
        [Required] public int StudentId { get; set; }
        [Required] public string PaymentType { get; set; } = string.Empty;
        [Required][Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
        [Required] public string PaymentMethod { get; set; } = string.Empty;
        [Required] public string Term          { get; set; } = string.Empty;
        [Required] public string Session       { get; set; } = string.Empty;
        public string Status      { get; set; } = "Paid";
        public string Remarks     { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty; // display only
    }
}
