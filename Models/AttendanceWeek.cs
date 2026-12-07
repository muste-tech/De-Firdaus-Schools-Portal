namespace DeFirdausPortal.Models
{
    /// <summary>
    /// One week of attendance for one student, already totalled so the portal never has to
    /// count rows in the browser.
    /// </summary>
    public class AttendanceWeek
    {
        /// <summary>Monday that starts the week.</summary>
        public DateTime WeekStart { get; set; }

        public DateTime WeekEnd => WeekStart.AddDays(6);

        public int Present { get; set; }
        public int Late    { get; set; }
        public int Absent  { get; set; }
        public int Total   => Present + Late + Absent;

        /// <summary>Attendance rate for the week, as a percentage.</summary>
        public decimal Rate => Total == 0 ? 0 : Math.Round((Present + Late) * 100m / Total, 1);

        /// <summary>Per-day status for this week, keyed by date (Monday..Sunday).</summary>
        public Dictionary<DateTime, string> Days { get; set; } = new();
    }

    /// <summary>
    /// A student's attendance for one term, summed up for the report sheet: days the school was
    /// open, days the student was present, and the resulting rate.
    /// </summary>
    public class AttendanceSummary
    {
        public string Term    { get; set; } = string.Empty;
        public string Session { get; set; } = string.Empty;

        public int DaysOpened  { get; set; }
        public int DaysPresent { get; set; }
        public int DaysLate    { get; set; }
        public int DaysAbsent  { get; set; }

        public decimal Rate => DaysOpened == 0
            ? 0
            : Math.Round((DaysPresent + DaysLate) * 100m / DaysOpened, 1);

        public static AttendanceSummary Empty(string term, string session) =>
            new() { Term = term, Session = session };
    }
}
