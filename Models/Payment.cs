namespace DeFirdausPortal.Models
{
    /// <summary>A school-fees payment record for one student and term.</summary>
    public class Payment
    {
        public int      Id             { get; set; }
        public int      StudentId      { get; set; }
        public string   PaymentType    { get; set; } = string.Empty;
        public decimal  TotalAmount    { get; set; }
        public decimal  AmountPaid     { get; set; }
        public decimal  Balance        { get; set; }
        public bool     IsInstalment   { get; set; }
        public string   PaymentMethod  { get; set; } = string.Empty;
        public string   ReceiptNo      { get; set; } = string.Empty;
        public string   Term           { get; set; } = string.Empty;
        public string   Session        { get; set; } = string.Empty;
        public string   Status         { get; set; } = "Pending";
        public DateTime PaidOn         { get; set; } = DateTime.UtcNow;
        public string   RecordedBy     { get; set; } = string.Empty;
        public string   Remarks        { get; set; } = string.Empty;
        public string?  ProofOfPayment { get; set; }
        public string?  TransactionRef { get; set; }

        public Student? Student { get; set; }
        public ICollection<InstalmentPayment> Instalments { get; set; } = new List<InstalmentPayment>();
    }
}
