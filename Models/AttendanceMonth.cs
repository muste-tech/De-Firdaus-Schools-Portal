namespace DeFirdausPortal.Models
{
    /// <summary>One calendar month of a student's attendance, for the portal's monthly summary.</summary>
    public class AttendanceMonth
    {
        public DateTime MonthStart { get; set; }
        public int      Present    { get; set; }
        public int      Late       { get; set; }
        public int      Absent     { get; set; }
        public int      Marked     { get; set; }

        public decimal Rate => Marked == 0
            ? 0
            : Math.Round((Present + Late) * 100m / Marked, 0);

        public string Label => MonthStart.ToString("MMMM yyyy");
    }
}
