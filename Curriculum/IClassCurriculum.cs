namespace DeFirdausPortal.Curriculum
{
    /// <summary>
    /// Curriculum definition for one class. Every class has its own file so the subject list can
    /// be changed without touching the portal code or any other class.
    /// </summary>
    public interface IClassCurriculum
    {
        /// <summary>The class this curriculum applies to, e.g. "Basic 3" or "SS 2".</summary>
        string ClassName { get; }

        /// <summary>Subjects examined in this class, in report-card order.</summary>
        string[] Subjects { get; }

        /// <summary>CA maximum for this class (school standard is 30).</summary>
        decimal CaMax => 30m;

        /// <summary>Exam maximum for this class (school standard is 70).</summary>
        decimal ExamMax => 70m;
    }

    /// <summary>
    /// Shared base so each class file only has to declare its name and subjects.
    /// </summary>
    public abstract class ClassCurriculum : IClassCurriculum
    {
        public abstract string ClassName { get; }
        public abstract string[] Subjects { get; }
        public virtual decimal CaMax => 30m;
        public virtual decimal ExamMax => 70m;
    }
}
