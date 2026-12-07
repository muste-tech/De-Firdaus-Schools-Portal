namespace DeFirdausPortal.Models
{
    /// <summary>A school running cost, recorded by the bursary.</summary>
    public class Expense
    {
        public int      Id          { get; set; }
        public string   Title       { get; set; } = string.Empty;
        public string   Category    { get; set; } = string.Empty;
        public decimal  Amount      { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string   PaidTo      { get; set; } = string.Empty;
        public string   ApprovedBy  { get; set; } = string.Empty;
        public string   Remarks     { get; set; } = string.Empty;
        public string   RecordedBy  { get; set; } = string.Empty;
        public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
    }
}
