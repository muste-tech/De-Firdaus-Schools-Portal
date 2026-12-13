namespace DeFirdausPortal.Curriculum
{
    /// <summary>SS 1 — senior secondary.</summary>
    public class Ss1Curriculum : ClassCurriculum
    {
        public override string ClassName => "SS 1";

        // The whole SS offer (core + Science + Arts + Commercial). The actual
        // pre-ticked list for a student is their core + their arm — see
        // SeniorSecondarySubjects.OfferedFor and SubjectCatalog.
        public override string[] Subjects => SeniorSecondarySubjects.All;
    }
}
