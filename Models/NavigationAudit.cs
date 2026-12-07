namespace DeFirdausPortal.Models
{
    /// <summary>Page-visit audit trail written by NavigationAuditMiddleware.</summary>
    public class NavigationAudit
    {
        public int      Id         { get; set; }
        public string   UserId     { get; set; } = string.Empty;
        public string   UserName   { get; set; } = string.Empty;
        public string   Role       { get; set; } = string.Empty;
        public string   Controller { get; set; } = string.Empty;
        public string   Action     { get; set; } = string.Empty;
        public string   Url        { get; set; } = string.Empty;
        public string   IpAddress  { get; set; } = string.Empty;
        public DateTime Timestamp  { get; set; } = DateTime.UtcNow;
    }
}
