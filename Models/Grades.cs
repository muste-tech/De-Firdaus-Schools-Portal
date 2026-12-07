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
