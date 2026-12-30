namespace DeFirdausPortal.Models
{
    /// <summary>
    /// Single source of truth for grade bands, subject remarks, class positions and the
    /// automatic teacher/proprietor comments. The entry screen, printable card and the
    /// student/parent portal all call these, so the numbers can never disagree.
    /// </summary>
    public static class Grades
    {
        public static string Letter(decimal total) =>
            total >= 70 ? "A" : total >= 60 ? "B" : total >= 50 ? "C" :
            total >= 45 ? "D" : total >= 40 ? "E" : "F";

        public static string SubjectRemark(decimal total) =>
            total >= 70 ? "Excellent" : total >= 60 ? "Very Good" : total >= 50 ? "Good" :
            total >= 45 ? "Fair" : total >= 40 ? "Pass" : "Fail";

        /// <summary>1st, 2nd, 3rd, 4th ... 11th, 12th, 13th.</summary>
        public static string Ordinal(int position)
        {
            if (position <= 0) return "-";
            var suffix = position % 100 is >= 11 and <= 13
                ? "th"
                : (position % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
            return $"{position}{suffix}";
        }

        /// <summary>Automatic class teacher comment from the term average.</summary>
        public static string AutoTeacherRemark(decimal average, string? firstName = null)
        {
            var name = string.IsNullOrWhiteSpace(firstName) ? "This student" : firstName;
            return average switch
            {
                >= 75 => $"{name} has an outstanding result. Keep up the excellent work.",
                >= 65 => $"{name} performed very well this term. A little more effort will earn a top position.",
                >= 55 => $"{name} has a good result. More consistency in class work will improve it further.",
                >= 45 => $"{name} passed but should work harder, especially on weaker subjects.",
                >= 40 => $"{name} is just above the pass mark. Serious improvement is needed next term.",
                > 0   => $"{name} needs urgent help at home and in class. Please see the school for a meeting.",
                _     => $"{name} has no recorded scores this term."
            };
        }

        /// <summary>Automatic proprietor comment from the term average.</summary>
        public static string AutoProprietorRemark(decimal average) =>
            average switch
            {
                >= 75 => "Excellent performance. The school is proud of this result.",
                >= 65 => "A very good result. Sustain this standard.",
                >= 55 => "A good result. Aim higher next term.",
                >= 45 => "An average result. More commitment is expected.",
                >= 40 => "A weak pass. Parents should monitor study habits closely.",
                > 0   => "Unsatisfactory. A meeting with the school is recommended.",
                _     => "No scores recorded for this term."
            };

        // Every text an automatic band can produce. Stored remarks are compared against
        // these so a previously-generated automatic remark is recognised as automatic
        // (and refreshed when scores change) instead of being mistaken for typed words.
        private static string[] AutoTeacherBandTexts(string? firstName)
        {
            var name = string.IsNullOrWhiteSpace(firstName) ? "This student" : firstName;
            return new[]
            {
                $"{name} has an outstanding result. Keep up the excellent work.",
                $"{name} performed very well this term. A little more effort will earn a top position.",
                $"{name} has a good result. More consistency in class work will improve it further.",
                $"{name} passed but should work harder, especially on weaker subjects.",
                $"{name} is just above the pass mark. Serious improvement is needed next term.",
                $"{name} needs urgent help at home and in class. Please see the school for a meeting.",
                $"{name} has no recorded scores this term."
            };
        }

        private static readonly string[] AutoProprietorBandTexts =
        {
            "Excellent performance. The school is proud of this result.",
            "A very good result. Sustain this standard.",
            "A good result. Aim higher next term.",
            "An average result. More commitment is expected.",
            "A weak pass. Parents should monitor study habits closely.",
            "Unsatisfactory. A meeting with the school is recommended.",
            "No scores recorded for this term."
        };

        /// <summary>
        /// True when a stored teacher remark is an automatic band text (not typed words).
        /// Matches the student's own name AND the generic "This student" form, because a
        /// remark generated before the student's name was known (or under an older scheme)
        /// must still be recognised as automatic — never mistaken for typed words.
        /// </summary>
        public static bool IsAutomaticTeacherRemark(string? stored, string? firstName) =>
            !string.IsNullOrWhiteSpace(stored) &&
            (AutoTeacherBandTexts(firstName).Any(t => string.Equals(t.Trim(), stored.Trim(), StringComparison.OrdinalIgnoreCase)) ||
             AutoTeacherBandTexts(null).Any(t => string.Equals(t.Trim(), stored.Trim(), StringComparison.OrdinalIgnoreCase)));

        /// <summary>True when a stored proprietor remark is just an automatic band text (not typed words).</summary>
        public static bool IsAutomaticProprietorRemark(string? stored) =>
            !string.IsNullOrWhiteSpace(stored) &&
            AutoProprietorBandTexts.Any(t => string.Equals(t, stored.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// The teacher remark to store on save. The entry form posts the box contents
        /// verbatim, so <paramref name="typed"/> is what the teacher sees — including
        /// when they deliberately cleared a previously typed remark (then the box
        /// posts blank and the automatic remark comes back, exactly as the page
        /// promises). A previously typed custom remark is only kept in the one case
        /// the box was never shown to them: legacy saves where the field is absent.
        /// </summary>
        /// <param name="typed">What was posted in the remark box (null = field absent).</param>
        /// <param name="stored">The remark currently stored on the card.</param>
        /// <param name="posted">True when the form actually posted the box (always true
        /// from the web entry screen). When true, blank means "back to automatic".</param>
        public static string ResolveTeacherRemark(string? typed, string? stored, decimal average, string? firstName, bool posted = true)
        {
            if (!string.IsNullOrWhiteSpace(typed)) return typed.Trim();
            if (!posted && !string.IsNullOrWhiteSpace(stored) && !IsAutomaticTeacherRemark(stored, firstName))
                return stored.Trim();
            return AutoTeacherRemark(average, firstName);
        }

        /// <summary>
        /// The proprietor remark to store on save: once the proprietor has countersigned,
        /// their stored remark is preserved verbatim; otherwise freshly typed words win,
        /// then a previously typed custom remark, then the automatic remark for the
        /// CURRENT average.
        /// </summary>
        public static string ResolveProprietorRemark(string? typed, string? stored, decimal average, bool preserveStored, bool posted = true)
        {
            if (preserveStored && !string.IsNullOrWhiteSpace(stored)) return stored.Trim();
            if (!string.IsNullOrWhiteSpace(typed)) return typed.Trim();
            // A blanked box returns to automatic (posted == true). When the field was
            // never shown/posted (legacy), a previously typed custom remark is kept.
            if (!posted && !string.IsNullOrWhiteSpace(stored) && !IsAutomaticProprietorRemark(stored))
                return stored.Trim();
            return AutoProprietorRemark(average);
        }

        /// <summary>Label for the 1-5 affective/psychomotor rating scale.</summary>
        public static string RatingLabel(int rating) => rating switch
        {
            5 => "Excellent",
            4 => "Very Good",
            3 => "Good",
            2 => "Fair",
            1 => "Poor",
            _ => "-"
        };
    }
}
