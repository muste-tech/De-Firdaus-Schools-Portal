namespace DeFirdausPortal.Models
{
    /// <summary>A school notice shown to a target group.</summary>
    public class Notice
    {
        public int      Id        { get; set; }
        public string   Title     { get; set; } = string.Empty;
        public string   Content   { get; set; } = string.Empty;
        public string   Target    { get; set; } = "All";   // All | Staff | Students | Parents
        public bool     IsActive  { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string   CreatedBy { get; set; } = string.Empty;
        public DateTime? ExpiresAt { get; set; }
    }
}
