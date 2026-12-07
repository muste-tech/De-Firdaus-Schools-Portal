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
    }
}
