namespace DeFirdausPortal.Models
{
    /// <summary>One subject row on a report card.</summary>
    public class SubjectScore
    {
        /// <summary>The <see cref="Models.Subject"/> row this row refers to, when known.</summary>
        public int    SubjectId   { get; set; }

        /// <summary>The <see cref="StudentSubject"/> row: this student's offer of the subject.</summary>
        public int    StudentSubjectId { get; set; }

        public string Subject { get; set; } = string.Empty;
        public decimal CA     { get; set; }
        public decimal Exam   { get; set; }
        public decimal Total  { get; set; }
        public string  Grade  { get; set; } = string.Empty;
        public string  Remark { get; set; } = string.Empty;

        /// <summary>
        /// False when no score was recorded for this subject in this term. The row is still
        /// printed (the student's subject list always lists every subject they offer) but is
        /// excluded from totals.
        /// </summary>
        public bool HasScore { get; set; }

        /// <summary>
        /// True when the student actually offers this subject (used by the teacher's
        /// subject picker over the full class curriculum). A subject with a saved score
        /// is always treated as offered, whatever this flag says.
        /// </summary>
        public bool IsOffered { get; set; } = true;

        // Populated only on the 3rd-term (cumulative) report.
        public decimal? FirstTerm  { get; set; }
        public decimal? SecondTerm { get; set; }
        public decimal? ThirdTerm  { get; set; }
        public decimal  CumTotal   { get; set; }
        public decimal  CumAverage { get; set; }

        /// <summary>
        /// This student's position in the class on this one subject (1 = highest cumulative
        /// score). Ties share a position. Zero when nobody in the class has a score for it.
        /// Populated only on the 3rd-term (cumulative) report.
        /// </summary>
        public int SubjectPosition { get; set; }

        /// <summary>Number of classmates scored in this subject — the "of N" in the position.</summary>
        public int SubjectClassSize { get; set; }
    }
}
