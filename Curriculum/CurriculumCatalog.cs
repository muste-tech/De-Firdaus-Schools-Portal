namespace DeFirdausPortal.Curriculum
{
    /// <summary>
    /// Resolves the curriculum for a class by name. Register a new class file in the map below;
    /// nothing else in the portal needs to change.
    /// </summary>
    public static class CurriculumCatalog
    {
        private static readonly Dictionary<string, IClassCurriculum> Map =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Basic 1"] = new Basic1Curriculum(),
                ["Basic 2"] = new Basic2Curriculum(),
                ["Basic 3"] = new Basic3Curriculum(),
                ["Basic 4"] = new Basic4Curriculum(),
                ["Basic 5"] = new Basic5Curriculum(),
                ["Basic 6"] = new Basic6Curriculum(),
                ["JSS 1"]   = new Jss1Curriculum(),
                ["JSS 2"]   = new Jss2Curriculum(),
                ["JSS 3"]   = new Jss3Curriculum(),
                ["SS 1"]    = new Ss1Curriculum(),
                ["SS 2"]    = new Ss2Curriculum(),
                ["SS 3"]    = new Ss3Curriculum()
            };

        /// <summary>Subjects for a class. Unknown classes fall back to Basic 1 so the UI never breaks.</summary>
        public static string[] SubjectsFor(string? className)
        {
            if (!string.IsNullOrWhiteSpace(className) && Map.TryGetValue(className.Trim(), out var curriculum))
                return curriculum.Subjects;
            return Map["Basic 1"].Subjects;
        }

        public static IClassCurriculum For(string? className)
        {
            if (!string.IsNullOrWhiteSpace(className) && Map.TryGetValue(className.Trim(), out var curriculum))
                return curriculum;
            return Map["Basic 1"];
        }

        public static bool Has(string? className) =>
            !string.IsNullOrWhiteSpace(className) && Map.ContainsKey(className.Trim());

        public static IReadOnlyCollection<IClassCurriculum> All => Map.Values;
    }
}
