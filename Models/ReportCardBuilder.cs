using DeFirdausPortal.Curriculum;

namespace DeFirdausPortal.Models
{
    /// <summary>
    /// Builds report cards from <see cref="Result"/> rows. Used by the teacher entry screen,
    /// the printable card, the student portal and the parent portal so numbers always match.
    /// </summary>
    public static class ReportCardBuilder
    {
        /// <summary>Overall score for one student in one term/session (sum of subject totals).</summary>
        public static decimal TermTotal(IEnumerable<Result> results) => results.Sum(r => r.Total);

        /// <summary>
        /// Builds one row per subject the student offers — the card never omits a subject just
        /// because a teacher hasn't scored it yet; <see cref="SubjectScore.HasScore"/> marks which
        /// rows count towards the totals. On 3rd Term the rows carry all three terms plus the
        /// cumulative average.
        /// </summary>
        /// <param name="subjects">The subjects this student offers, in report order.</param>
        public static List<SubjectScore> BuildSubjects(
            IEnumerable<Subject> subjects,
            IEnumerable<Result> allResults,
            string term,
            string session)
        {
            var list = new List<SubjectScore>();
            var cumulative = term == Terms.Third;

            foreach (var subject in subjects)
            {
                var mine = allResults.Where(r =>
                    r.Session == session &&
                    string.Equals(r.Subject, subject.Name, StringComparison.OrdinalIgnoreCase)).ToList();

                var thisTerm = mine.FirstOrDefault(r => r.Term == term);

                var row = new SubjectScore
                {
                    SubjectId        = subject.Id,
                    StudentSubjectId = 0,
                    Subject          = subject.Name,
                    HasScore         = thisTerm != null,
                    CA               = thisTerm?.CA     ?? 0,
                    Exam             = thisTerm?.Exam   ?? 0,
                    Total            = thisTerm?.Total  ?? 0,
                    Grade            = thisTerm?.Grade  ?? "-",
                    Remark           = thisTerm?.Remark ?? "-"
                };

                if (cumulative)
                {
                    row.FirstTerm  = mine.FirstOrDefault(r => r.Term == Terms.First)?.Total;
                    row.SecondTerm = mine.FirstOrDefault(r => r.Term == Terms.Second)?.Total;
                    row.ThirdTerm  = thisTerm?.Total;

                    var recorded = new[] { row.FirstTerm, row.SecondTerm, row.ThirdTerm }
                        .Where(v => v.HasValue).Select(v => v!.Value).ToList();
                    row.CumTotal   = recorded.Sum();
                    row.CumAverage = recorded.Count > 0 ? Math.Round(row.CumTotal / recorded.Count, 2) : 0;
                    row.HasScore   = recorded.Count > 0;
                }

                list.Add(row);
            }

            return list;
        }

        /// <summary>
        /// Convenience overload for callers that only have a class name (e.g. ranking a whole
        /// class). Uses the curriculum list, which mirrors the enrolled subjects.
        /// </summary>
        public static List<SubjectScore> BuildSubjects(
            string className,
            IEnumerable<Result> allResults,
            string term,
            string session)
            => BuildSubjects(
                CurriculumCatalog.SubjectsFor(className)
                    .Select(name => new Subject { Name = name, ClassName = className }),
                allResults, term, session);

        /// <summary>
        /// The score a card displays for a term: the sum of scored subject totals, or on a
        /// 3rd-term card the sum of all three terms. Used for both the card total and ranking.
        /// </summary>
        public static decimal DisplayTotal(IEnumerable<SubjectScore> rows, string term)
            => rows.Where(r => r.HasScore).Sum(r => term == Terms.Third ? r.CumTotal : r.Total);

        public static decimal DisplayTotal(string className, IEnumerable<Result> allResults, string term, string session)
            => DisplayTotal(BuildSubjects(className, allResults, term, session), term);
    }
}
