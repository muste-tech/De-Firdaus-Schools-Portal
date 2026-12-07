namespace DeFirdausPortal.Models
{
    /// <summary>Everything a report card view needs, assembled in the controller.</summary>
    public class ReportCardView
    {
        public Student Student   { get; set; } = new();
        public string  ClassName { get; set; } = string.Empty;
        public string  Term      { get; set; } = string.Empty;
        public string  Session   { get; set; } = string.Empty;
        public bool    IsCumulative { get; set; }
        public bool    IsPublished  { get; set; }

        public List<SubjectScore> Subjects { get; set; } = new();

        public decimal Total     { get; set; }
        public decimal Average   { get; set; }
        public int     Position  { get; set; }
        public int     ClassSize { get; set; }

        public int DaysOpened  { get; set; }
        public int DaysPresent { get; set; }
        public int DaysLate    { get; set; }

        public ReportCard Assessment { get; set; } = new();

        public string TeacherRemark    { get; set; } = string.Empty;
        public string ProprietorRemark { get; set; } = string.Empty;
    }
}
