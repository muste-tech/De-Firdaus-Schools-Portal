namespace DeFirdausPortal.Models
{
    /// <summary>A prospective pupil's application, submitted from the public site.</summary>
    public class AdmissionApplication
    {
        public int      Id             { get; set; }
        public string   ApplicationNo  { get; set; } = string.Empty;
        public string   FirstName      { get; set; } = string.Empty;
        public string   LastName       { get; set; } = string.Empty;
        public string   MiddleName     { get; set; } = string.Empty;
        public string   Gender         { get; set; } = string.Empty;
        public DateTime DateOfBirth    { get; set; }
        public string   ClassApplying  { get; set; } = string.Empty;
        public string   ParentName     { get; set; } = string.Empty;
        public string   ParentPhone    { get; set; } = string.Empty;
        public string   ParentEmail    { get; set; } = string.Empty;
        public string   Address        { get; set; } = string.Empty;
        public string   PreviousSchool { get; set; } = string.Empty;
        public string   Religion       { get; set; } = string.Empty;

        public string   PaymentMethod  { get; set; } = string.Empty;
        public string   PaymentStatus  { get; set; } = "Pending";
        public string?  TransactionRef { get; set; }
        public string?  ProofOfPayment { get; set; }
        public decimal  FormFee        { get; set; } = 5000;

        public string   Status         { get; set; } = "Pending";
        public string   Type           { get; set; } = "Full";
        public string   Remarks        { get; set; } = string.Empty;
        public DateTime AppliedAt      { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt    { get; set; }
        public string   ReviewedBy     { get; set; } = string.Empty;
    }
}
