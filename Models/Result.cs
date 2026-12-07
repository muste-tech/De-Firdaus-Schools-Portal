namespace DeFirdausPortal.Models
{
    /// <summary>
    /// One subject score for one student in one term: CA out of 30, Exam out of 70.
    ///
    /// The score points at a <see cref="StudentSubject"/> row, so it is always a subject this
    /// student offers. <see cref="SubjectName"/> is kept as a denormalised copy so reports still
    /// read correctly if the subject is later renamed.
    /// </summary>
    public class Result
    {
        public int    Id               { get; set; }
        public int    StudentId        { get; set; }
        public int?   StudentSubjectId { get; set; }

        /// <summary>Snapshot of the subject name at the time the score was entered.</summary>
        public string Subject          { get; set; } = string.Empty;

        public string ClassName { get; set; } = string.Empty;
        public string Term      { get; set; } = string.Empty;
        public string Session   { get; set; } = string.Empty;

        /// <summary>Continuous assessment, out of 30.</summary>
        public decimal CA { get; set; }

        /// <summary>Examination, out of 70.</summary>
        public decimal Exam { get; set; }

        public decimal  Total     { get; set; }
        public string   Grade     { get; set; } = string.Empty;
        public string   Remark    { get; set; } = string.Empty;
        public string   EnteredBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Student?        Student        { get; set; }
        public StudentSubject? StudentSubject { get; set; }
    }
}
