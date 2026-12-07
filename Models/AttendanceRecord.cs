namespace DeFirdausPortal.Models
{
    /// <summary>
    /// One student's attendance for one school day.
    ///
    /// <see cref="WeekStart"/> is the Monday of the week the date falls in. It is stored rather
    /// than computed so the weekly view is an indexed lookup instead of a scan over every row.
    /// </summary>
    public class AttendanceRecord
    {
        public int      Id        { get; set; }
        public int      StudentId { get; set; }
        public string   ClassName { get; set; } = string.Empty;

        /// <summary>The day attendance was taken (date only, time is always midnight).</summary>
        public DateTime Date      { get; set; }

        /// <summary>Monday of the week containing <see cref="Date"/>. Indexed for weekly views.</summary>
        public DateTime WeekStart { get; set; }

        /// <summary>Present | Absent | Late | Excused</summary>
        public string Status { get; set; } = string.Empty;

        public string MarkedBy { get; set; } = string.Empty;
        public string Term      { get; set; } = string.Empty;
        public string Session   { get; set; } = string.Empty;

        public Student? Student { get; set; }

        public bool IsPresent => Status == "Present";
        public bool IsAbsent  => Status == "Absent";
        public bool IsLate    => Status == "Late";

        /// <summary>Counts as attendance for the term's present-days figure.</summary>
        public bool CountsAsPresent => Status == "Present" || Status == "Late";
    }
}
