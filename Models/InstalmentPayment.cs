namespace DeFirdausPortal.Models
{
    /// <summary>One instalment paid against a <see cref="Payment"/>.</summary>
    public class InstalmentPayment
    {
        public int      Id             { get; set; }
        public int      PaymentId      { get; set; }
        public decimal  Amount         { get; set; }
        public DateTime PaidOn         { get; set; } = DateTime.UtcNow;
        public string   Method         { get; set; } = string.Empty;
        public string   RecordedBy     { get; set; } = string.Empty;
        public string?  TransactionRef { get; set; }

        public Payment? Payment { get; set; }
    }
}
