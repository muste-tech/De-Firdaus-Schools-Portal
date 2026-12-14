namespace DeFirdausPortal.Curriculum
{
    /// <summary>
    /// The full Senior Secondary subject offer, split by arm.
    ///
    /// SS students take a common core plus the subjects of ONE arm (Science, Arts
    /// or Commercial). The report-sheet picker shows every subject below and
    /// pre-ticks the student's core + their arm's subjects, so a Science student
    /// never has to hunt through Marketing rows, and an Arts student never sees
    /// Chemistry ticked. The teacher can still tick/untick freely per student.
    ///
    /// To change what an arm offers, edit the list here — it flows everywhere
    /// (Subject rows, enrolment, the picker) automatically.
    /// </summary>
    public static class SeniorSecondarySubjects
    {
        /// <summary>
        /// Every SS student takes these, whatever their arm. The two religion
        /// subjects and three Nigerian languages live in the picker as separate
        /// rows too (the teacher ticks the one each student offers) — see
        /// <see cref="Choices"/>, they are NOT pre-ticked.
        /// </summary>
        public static readonly string[] Core =
        {
            "English Language",
            "Mathematics",
            "Civic Education",
            "Physical and Health Education"
        };

        /// <summary>
        /// Extra subjects any SS student may offer depending on their school's
        /// choice: one religion (CRS or IRS), one Nigerian language (Yoruba,
        /// Hausa or Igbo), computer studies, French/Arabic, and the general
        /// studies. Shown unticked in the picker for the teacher to choose.
        /// </summary>
        public static readonly string[] Choices =
        {
            "Christian Religious Studies",
            "Islamic Religious Studies",
            "Yoruba Language",
            "Hausa Language",
            "Igbo Language",
            "Computer Studies",
            "French Language",
            "Arabic Language",
            "General Paper",
            "Project Work"
        };

        /// <summary>Science arm subjects (on top of the core).</summary>
        public static readonly string[] Science =
        {
            "Biology",
            "Chemistry",
            "Physics",
            "Further Mathematics",
            "Mathematics (Further)",
            "Agricultural Science",
            "Geography",
            "Technical Drawing",
            "Food and Nutrition",
            "Animal Husbandry",
            "Fisheries",
            "Forestry",
            "Health Science",
            "Basic Electronics",
            "Metalwork",
            "Woodwork",
            "Building Construction",
            "Data Processing"
        };

        /// <summary>Arts/Humanities arm subjects (on top of the core).</summary>
        public static readonly string[] Arts =
        {
            "Literature-in-English",
            "Government",
            "Economics",
            "History",
            "Christian Religious Studies",
            "Islamic Religious Studies",
            "Hausa Language",
            "Yoruba Language",
            "Igbo Language",
            "Geography",
            "Financial Accounting",
            "Commerce",
            "Marketing",
            "Office Practice",
            "Business Studies",
            "Agricultural Science",
            "Food and Nutrition",
            "Home Management",
            "Clothing and Textiles",
            "Music",
            "Fine and Applied Arts",
            "Theatre Arts",
            "Physical and Health Education",
            "Computer Studies",
            "French Language",
            "Arabic Language",
            "Principles of Accounts",
            "Book Keeping",
            "Shorthand",
            "Typewriting",
            "Catering Craft Practice",
            "Garment Making",
            "Leather Goods Manufacturing and Repair"
        };

        /// <summary>Commercial arm subjects (on top of the core).</summary>
        public static readonly string[] Commercial =
        {
            "Financial Accounting",
            "Economics",
            "Commerce",
            "Marketing",
            "Office Practice",
            "Business Studies",
            "Store Management",
            "Insurance",
            "Book Keeping",
            "Principles of Accounts",
            "Further Mathematics",
            "Geography",
            "Agricultural Science",
            "Food and Nutrition",
            "Data Processing",
            "Computer Studies",
            "Shorthand",
            "Typewriting",
            "Catering Craft Practice",
            "Garment Making"
        };

        /// <summary>The subjects of one arm (empty for an unknown arm).</summary>
        public static string[] ForArm(string? arm) => (arm ?? "").Trim().ToLowerInvariant() switch
        {
            "science"    => Science,
            "arts"       => Arts,
            "commercial" => Commercial,
            _            => Array.Empty<string>()
        };

        /// <summary>
        /// Every subject offered anywhere in senior secondary, in report order:
        /// core first, then each arm's subjects. This is the picker's full list
        /// for an SS student whose arm is not set yet.
        /// </summary>
        public static readonly string[] All = Core
            .Concat(Science).Concat(Arts).Concat(Commercial).Concat(Choices)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        /// <summary>
        /// The subjects pre-ticked for a student in this arm: core + arm subjects.
        /// With no arm picked yet, only the core is pre-ticked.
        /// </summary>
        public static string[] OfferedFor(string? arm) =>
            Core.Concat(ForArm(arm)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        /// <summary>Which arm a subject belongs to (for grouping in the picker), or "Core".</summary>
        public static string GroupOf(string subject)
        {
            if (Core.Contains(subject, StringComparer.OrdinalIgnoreCase))    return "Core";
            if (Science.Contains(subject, StringComparer.OrdinalIgnoreCase)) return "Science";
            if (Arts.Contains(subject, StringComparer.OrdinalIgnoreCase))    return "Arts";
            if (Commercial.Contains(subject, StringComparer.OrdinalIgnoreCase)) return "Commercial";
            if (Choices.Contains(subject, StringComparer.OrdinalIgnoreCase)) return "Choose for this student";
            return "Other";
        }
    }
}
