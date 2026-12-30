namespace DeFirdausPortal.Models
{
    /// <summary>
    /// A subject a single student actually offers. Created from the class curriculum when the
    /// student is enrolled, and reused by every term's score. Scores are keyed to this row, so a
    /// student's report can only ever contain subjects they offer.
    /// </summary>
    public class StudentSubject
    {
        public int    Id        { get; set; }
        public int    StudentId { get; set; }
        public int    SubjectId { get; set; }

        /// <summary>False when the student has dropped the subject; dropped rows keep their history.</summary>
        public bool   IsActive  { get; set; } = true;

        /// <summary>
        /// Which term this offer choice belongs to ("1st Term" etc.). Empty means the
        /// enrolment default, which applies to every term until the teacher saves a
        /// specific term's card — from then on that term has its own rows, so unticking
        /// a subject in 2nd Term can never change (or delete scores from) 1st Term.
        /// </summary>
        public string Term      { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Student? Student { get; set; }
        public Subject? Subject { get; set; }
    }
}
