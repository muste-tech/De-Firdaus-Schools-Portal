namespace DeFirdausPortal.Models
{
    /// <summary>A pupil. <see cref="ParentEmail"/> links the pupil to a Parent login account.</summary>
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

        /// <summary>Matched against a Parent account's email to give read-only access.</summary>
        public string   ParentEmail { get; set; } = string.Empty;

        public string   ClassName   { get; set; } = string.Empty;
        public string   Section     { get; set; } = "A";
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
