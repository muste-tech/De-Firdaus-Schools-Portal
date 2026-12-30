using DeFirdausPortal.Curriculum;
using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// Assembles a complete <see cref="ReportCardView"/>: subject rows, term total, average,
    /// class position and automatic remarks. Every place that shows a report card uses this,
    /// so the teacher, student and parent always see identical figures.
    /// </summary>
    public static class ReportCardAssembler
    {
        public static async Task<ReportCardView> BuildAsync(
            ApplicationDbContext db, Student student, string term, string session)
        {
            // All of this student's scores for the session (all terms — needed for a 3rd-term card).
            var myResults = await db.Results
                .Where(r => r.StudentId == student.Id && r.Session == session)
                .ToListAsync();

            // Only the subjects the teacher has CHOSEN for this student appear on the
            // finished card (active offers), plus any subject already scored this term
            // so a historical score is never stranded. Everything else — the rest of
            // the class curriculum the teacher unticked — stays off the card.
            var subjects = await SubjectCatalog.ForStudentAsync(db, student, term);
            var scoredThisTerm = myResults
                .Where(r => r.Term == term)
                .Select(r => r.Subject)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var extras = scoredThisTerm
                .Where(n => !subjects.Any(s => string.Equals(s.Name, n, StringComparison.OrdinalIgnoreCase)))
                .Select(n => new Subject { Name = n, ClassName = student.ClassName })
                .ToList();
            var mainOrder = CurriculumCatalog.SubjectsFor(student.ClassName).ToList();
            subjects = subjects.Concat(extras)
                .OrderBy(s => mainOrder.FindIndex(n => string.Equals(n, s.Name, StringComparison.OrdinalIgnoreCase)) is var i && i >= 0 ? i : int.MaxValue)
                .ThenBy(s => s.Name)
                .ToList();
            var rows = ReportCardBuilder.BuildSubjects(subjects, myResults, term, session);
            var cumulative = term == Terms.Third;
            var scored = rows.Where(r => r.HasScore).ToList();

            // Total and average come only from subjects that actually have a score.
            decimal total, average;
            if (cumulative)
            {
                var termCount = scored.Sum(r => new[] { r.FirstTerm, r.SecondTerm, r.ThirdTerm }
                    .Count(v => v.HasValue));
                total   = scored.Sum(r => r.CumTotal);
                average = termCount == 0 ? 0 : Math.Round(total / termCount, 2);
            }
            else
            {
                total   = scored.Sum(r => r.Total);
                average = scored.Count == 0 ? 0 : Math.Round(total / scored.Count, 2);
            }

            // Class position — rank every active classmate on the same basis.
            var classmates = await db.Students
                .Where(s => s.ClassName == student.ClassName && s.IsActive)
                .Select(s => new { s.Id, s.ClassName })
                .ToListAsync();

            var classmateIds = classmates.Select(c => c.Id).ToList();

            var classResults = await db.Results
                .Where(r => classmateIds.Contains(r.StudentId) && r.Session == session)
                .ToListAsync();

            // Build each classmate's subject rows once: they are needed both for the overall
            // position and (on a 3rd-term card) for the per-subject positions. Ranking uses
            // each classmate's OWN chosen subjects (the same rule as the printed card), so
            // an unticked subject can never inflate anyone's total.
            var classmateOfferRows = await db.StudentSubjects
                .Include(ss => ss.Subject)
                .Where(ss => classmateIds.Contains(ss.StudentId))
                .ToListAsync();

            // Each classmate's effective offers for THIS term (term rows win, else default).
            var classmateOffers = classmates
                .SelectMany(c => SubjectCatalog.EffectiveRows(
                        classmateOfferRows.Where(o => o.StudentId == c.Id), term)
                    .Where(o => o.IsActive)
                    .Select(o => new { o.StudentId, IsActive = o.IsActive, Subject = o.Subject?.Name ?? "" }))
                .ToList();

            var classmateRows = new Dictionary<int, List<SubjectScore>>();
            foreach (var c in classmates)
            {
                // Chosen subjects for this classmate: their active offers, plus anything
                // already scored this term (mirrors the printed card's rule).
                var chosen = classmateOffers
                    .Where(o => o.StudentId == c.Id && o.IsActive)
                    .Select(o => o.Subject)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var theirResults = classResults.Where(r => r.StudentId == c.Id).ToList();
                foreach (var r in theirResults.Where(r => r.Term == term))
                    chosen.Add(r.Subject);

                var curriculum = CurriculumCatalog.SubjectsFor(c.ClassName);
                var order = curriculum.ToList();
                var mateSubjects = curriculum
                    .Where(n => chosen.Contains(n))
                    .Select(n => new Subject { Name = n, ClassName = c.ClassName })
                    .OrderBy(s => order.IndexOf(s.Name))
                    .ToList();

                // Scored subjects outside the curriculum file still rank (history).
                mateSubjects.AddRange(theirResults
                    .Where(r => r.Term == term && !mateSubjects.Any(s => string.Equals(s.Name, r.Subject, StringComparison.OrdinalIgnoreCase)))
                    .Select(r => new Subject { Name = r.Subject, ClassName = c.ClassName })
                    .DistinctBy(s => s.Name, StringComparer.OrdinalIgnoreCase));

                classmateRows[c.Id] = ReportCardBuilder.BuildSubjects(mateSubjects, theirResults, term, session);
            }

            var ranked = classmates
                .Select(c => new { c.Id, Total = ReportCardBuilder.DisplayTotal(classmateRows[c.Id], term) })
                .Where(x => x.Total > 0)
                .OrderByDescending(x => x.Total)
                .ToList();

            var myTotal  = ranked.FirstOrDefault(r => r.Id == student.Id)?.Total ?? 0;
            var position = myTotal > 0 ? 1 + ranked.Count(r => r.Total > myTotal) : 0;

            // Per-subject position: only meaningful at the end of the session, when each
            // subject has a cumulative total to compare across the class.
            if (cumulative)
            {
                foreach (var row in rows.Where(r => r.HasScore))
                {
                    var classScores = classmateRows.Values
                        .Select(list => list.FirstOrDefault(x =>
                            string.Equals(x.Subject, row.Subject, StringComparison.OrdinalIgnoreCase)))
                        .Where(x => x is { HasScore: true })
                        .Select(x => x!.CumTotal)
                        .ToList();

                    row.SubjectClassSize = classScores.Count;
                    row.SubjectPosition  = classScores.Count == 0
                        ? 0
                        : 1 + classScores.Count(score => score > row.CumTotal);
                }
            }

            // Behaviour / attendance record, if the teacher has saved one.
            var assessment = await db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == student.Id && c.Term == term && c.Session == session);

            // Custom-typed remarks are shown as entered. A stored AUTOMATIC remark is
            // ALWAYS recomputed from the live average — even on a signed sheet — because
            // an automatic remark is derived from the scores, not attested words: a
            // student averaging 93 must never be shown "needs urgent help". Truly typed
            // words stay frozen on a locked sheet (they are part of what was signed).
            // Once the proprietor reopens a signed card (see ProprietorController),
            // the signatures are removed and the sheet becomes editable again.
            var teacherRemark = !string.IsNullOrWhiteSpace(assessment?.TeacherRemark)
                                && !Grades.IsAutomaticTeacherRemark(assessment.TeacherRemark, student.FirstName)
                ? assessment!.TeacherRemark
                : Grades.AutoTeacherRemark(average, student.FirstName);

            var proprietorRemark = !string.IsNullOrWhiteSpace(assessment?.ProprietorRemark)
                                   && !Grades.IsAutomaticProprietorRemark(assessment.ProprietorRemark)
                ? assessment!.ProprietorRemark
                : Grades.AutoProprietorRemark(average);

            return new ReportCardView
            {
                Student          = student,
                ClassName        = student.ClassName,
                Term             = term,
                Session          = session,
                IsCumulative     = cumulative,
                IsPublished      = assessment?.IsPublished ?? false,
                Subjects         = rows,
                Total            = total,
                Average          = average,
                Position         = position,
                ClassSize        = ranked.Count,
                DaysOpened       = assessment?.DaysSchoolOpened ?? 0,
                DaysPresent      = assessment?.DaysPresent ?? 0,
                DaysLate         = assessment?.DaysLate ?? 0,
                Assessment       = assessment ?? new ReportCard(),
                TeacherRemark    = teacherRemark,
                ProprietorRemark = proprietorRemark
            };
        }

        /// <summary>
        /// Records that a card was opened in the portal, so the teacher can see which sheets
        /// the student has checked. Only the first view timestamp is kept.
        /// </summary>
        public static async Task MarkViewedAsync(
            ApplicationDbContext db, int studentId, string term, string session)
        {
            var card = await db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == studentId && c.Term == term && c.Session == session && c.IsPublished);
            if (card == null) return;

            if (card.StudentViewedAt == null)
            {
                card.StudentViewedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
        }
    }
}
