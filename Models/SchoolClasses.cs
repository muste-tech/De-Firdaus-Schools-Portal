namespace DeFirdausPortal.Models
{
    /// <summary>The classes the school runs, in reporting order.</summary>
    public static class SchoolClasses
    {
        public static readonly string[] Primary   = { "Basic 1", "Basic 2", "Basic 3", "Basic 4", "Basic 5", "Basic 6" };
        public static readonly string[] Secondary = { "JSS 1", "JSS 2", "JSS 3", "SS 1", "SS 2", "SS 3" };

        public static readonly string[] All =
        {
            "Basic 1", "Basic 2", "Basic 3", "Basic 4", "Basic 5", "Basic 6",
            "JSS 1", "JSS 2", "JSS 3", "SS 1", "SS 2", "SS 3"
        };

        public static bool IsSecondary(string? cls) =>
            !string.IsNullOrWhiteSpace(cls) && Secondary.Contains(cls);

        /// <summary>Senior Secondary classes (SS 1–3) — the ones split into arms.</summary>
        public static readonly string[] SeniorSecondary = { "SS 1", "SS 2", "SS 3" };

        /// <summary>
        /// The SS arms. A senior-secondary student belongs to exactly one arm, and that
        /// arm (plus the core subjects every SS student takes) decides the subject list
        /// pre-ticked on their report sheet.
        /// </summary>
        public static readonly string[] Arms = { "Science", "Arts", "Commercial" };

        public static bool IsSeniorSecondary(string? cls) =>
            !string.IsNullOrWhiteSpace(cls) && SeniorSecondary.Contains(cls);

        /// <summary>True when <paramref name="arm"/> is one of the real SS arms.</summary>
        public static bool IsValidArm(string? arm) =>
            !string.IsNullOrWhiteSpace(arm) && Arms.Contains(arm.Trim(), StringComparer.OrdinalIgnoreCase);

        /// <summary>Normalises an arm name ("" for non-SS / unknown), so stored values are consistent.</summary>
        public static string NormaliseArm(string? cls, string? arm)
        {
            if (!IsSeniorSecondary(cls) || string.IsNullOrWhiteSpace(arm)) return "";
            var match = Arms.FirstOrDefault(a => string.Equals(a, arm.Trim(), StringComparison.OrdinalIgnoreCase));
            return match ?? "";
        }
    }
}
