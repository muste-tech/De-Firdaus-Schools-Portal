namespace DeFirdausPortal.Models
{
    /// <summary>
    /// Teacher's assessment of one student for one term. Subject scores live in
    /// <see cref="Result"/>; this holds attendance, behaviour, remarks and publication state.
    /// Position, total and average are calculated at render time so they never go stale.
    /// </summary>
    public class ReportCard
    {
        public int    Id        { get; set; }
        public int    StudentId { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public string Term      { get; set; } = string.Empty;
        public string Session   { get; set; } = string.Empty;

        // Attendance for the term, summed once and stored so the sheet never recounts rows.
        // These are refreshed by AttendanceService whenever attendance is saved.
        public int DaysSchoolOpened { get; set; }
        public int DaysPresent      { get; set; }
        public int DaysLate         { get; set; }

        // Affective domain — rate 1 (poor) to 5 (excellent)
        public int Punctuality { get; set; } = 3;
        public int Neatness    { get; set; } = 3;
        public int Politeness  { get; set; } = 3;
        public int Honesty     { get; set; } = 3;
        public int Cooperation { get; set; } = 3;
        public int Leadership  { get; set; } = 3;

        // Psychomotor domain — rate 1 to 5
        public int Handwriting   { get; set; } = 3;
        public int VerbalFluency { get; set; } = 3;
        public int Sports        { get; set; } = 3;
        public int Creativity    { get; set; } = 3;
        public int HandlingTools { get; set; } = 3;

        public string TeacherRemark    { get; set; } = string.Empty;
        public string ProprietorRemark { get; set; } = string.Empty;

        /// <summary>
        /// Signatures. The teacher signs the sheet before it can be published; the proprietor
        /// countersigns it afterwards. A signature is the signer's name captured with the moment
        /// it was applied, which is enough to show who attested to the sheet and when.
        /// </summary>
        public string?   TeacherSignature    { get; set; }
        public DateTime? TeacherSignedAt     { get; set; }
        public string?   ProprietorSignature { get; set; }
        public DateTime? ProprietorSignedAt  { get; set; }

        public bool IsTeacherSigned    => !string.IsNullOrWhiteSpace(TeacherSignature);
        public bool IsProprietorSigned => !string.IsNullOrWhiteSpace(ProprietorSignature);

        /// <summary>
        /// Once either signature is present the sheet is attested: scores, behaviour,
        /// attendance figures and remarks may no longer be changed by the teacher.
        /// (Unpublish alone does not unlock it — the proprietor must reopen the sheet,
        /// which removes both signatures; see ProprietorController.ReopenReportCard.)
        /// </summary>
        public bool IsLocked => IsTeacherSigned || IsProprietorSigned || IsPublished;

        /// <summary>When true, the student can see this report card in the portal.</summary>
        public bool IsPublished { get; set; }

        /// <summary>
        /// Why the proprietor reopened this signed sheet for correction (see
        /// ProprietorController.ReopenReportCard). Kept on the record so the audit
        /// trail shows who unlocked a signed card and why; cleared when both
        /// signatures are gathered again.
        /// </summary>
        public string?   ReopenReason     { get; set; }
        public DateTime? ReopenedAt       { get; set; }
        public string?   ReopenedBy       { get; set; }

        /// <summary>When the student opened this card in the portal (null = not yet seen).</summary>
        public DateTime? StudentViewedAt { get; set; }

        public string    EnteredBy { get; set; } = string.Empty;
        public DateTime  CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime  UpdatedAt { get; set; } = DateTime.UtcNow;

        public Student? Student { get; set; }
    }
}
