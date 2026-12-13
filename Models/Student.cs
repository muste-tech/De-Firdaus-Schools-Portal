namespace DeFirdausPortal.Models
{
    /// <summary>A pupil. Guardian contact details are kept for the school office; students sign
    /// in with their own account only.</summary>
    public class Student
    {
        public int      Id          { get; set; }
        public string   UserId      { get; set; } = string.Empty;
        public string   AdmissionNo { get; set; } = string.Empty;
        public string   FirstName   { get; set; } = string.Empty;
        public string   LastName    { get; set; } = string.Empty;
        public string   MiddleName  { get; set; } = string.Empty;
        public string   Gender      { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string   Address     { get; set; } = string.Empty;
        public string   PhoneNumber { get; set; } = string.Empty;

        public string   ParentName  { get; set; } = string.Empty;
        public string   ParentPhone { get; set; } = string.Empty;

        public string   ClassName   { get; set; } = string.Empty;
        public string   Section     { get; set; } = "A";

        /// <summary>
        /// Senior Secondary arm: "Science", "Arts" or "Commercial" (empty for
        /// Primary/JSS, who have no arms). This is what decides which SS subjects
        /// the student is offered on their report sheet — the arm's subjects are
        /// pre-ticked (see SubjectCatalog), and the teacher can still adjust.
        /// </summary>
        public string   Arm         { get; set; } = string.Empty;
        public string   Session     { get; set; } = string.Empty;
        public string   Religion    { get; set; } = string.Empty;
        public bool     IsActive    { get; set; } = true;
        public DateTime EnrolledAt  { get; set; } = DateTime.UtcNow;
        public string?  PhotoPath   { get; set; }

        public ApplicationUser?              User        { get; set; }
        public ICollection<Payment>          Payments    { get; set; } = new List<Payment>();
        public ICollection<AttendanceRecord> Attendances { get; set; } = new List<AttendanceRecord>();
        public ICollection<Result>           Results     { get; set; } = new List<Result>();
        public ICollection<ReportCard>       ReportCards { get; set; } = new List<ReportCard>();

        /// <summary>The subjects this student offers, one row per subject.</summary>
        public ICollection<StudentSubject>   Subjects    { get; set; } = new List<StudentSubject>();
    }
}
