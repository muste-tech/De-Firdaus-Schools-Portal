namespace DeFirdausPortal.Curriculum
{
    /// <summary>SS 3 — senior secondary, prepares for WASSCE/NECO.</summary>
    public class Ss3Curriculum : ClassCurriculum
    {
        public override string ClassName => "SS 3";

        // The whole SS offer (core + Science + Arts + Commercial). The actual
        // pre-ticked list for a student is their core + their arm — see
        // SeniorSecondarySubjects.OfferedFor and SubjectCatalog.
        public override string[] Subjects => SeniorSecondarySubjects.All;
    }
}
