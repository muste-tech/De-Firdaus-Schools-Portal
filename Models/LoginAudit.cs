namespace DeFirdausPortal.Models
{
    /// <summary>Sign-in / sign-out audit trail.</summary>
    public class LoginAudit
    {
        public int      Id        { get; set; }
        public string   UserId    { get; set; } = string.Empty;
        public string   UserName  { get; set; } = string.Empty;
        public string   FullName  { get; set; } = string.Empty;
        public string   Role      { get; set; } = string.Empty;
        public string   Action    { get; set; } = string.Empty;
        public string   IpAddress { get; set; } = string.Empty;
        public string   UserAgent { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
