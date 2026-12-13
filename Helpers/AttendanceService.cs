using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// Attendance maths, kept in one place.
    ///
    /// Daily rows are the record of truth. The per-term figures a report sheet shows are summed
    /// once and stored on the <see cref="ReportCard"/>, so opening a report card (or a parent
    /// portal page) reads a handful of numbers instead of aggregating every attendance row.
    /// </summary>
    public static class AttendanceService
    {
        /// <summary>Monday of the week a date falls in.</summary>
        public static DateTime WeekStartFor(DateTime date)
        {
            var d = date.Date;
            var offset = ((int)d.DayOfWeek + 6) % 7;   // Monday = 0 … Sunday = 6
            return d.AddDays(-offset);
        }

        /// <summary>
        /// Totals for one student, one term, one session — straight from the daily rows.
        /// </summary>
        public static async Task<AttendanceSummary> SummariseAsync(
            ApplicationDbContext db, int studentId, string term, string session,
            CancellationToken ct = default)
        {
            var rows = await db.Attendances
                .Where(a => a.StudentId == studentId && a.Term == term && a.Session == session)
                .Select(a => a.Status)
                .ToListAsync(ct);

            var present = rows.Count(s => s == "Present");
            var late    = rows.Count(s => s == "Late");
            var absent  = rows.Count(s => s == "Absent");

            return new AttendanceSummary
            {
                Term        = term,
                Session     = session,
                // Every marked day is a day the school was open for that student.
                DaysOpened  = rows.Count,
                DaysPresent = present,
                DaysLate    = late,
                DaysAbsent  = absent
            };
        }

        /// <summary>
        /// Recomputes a term's attendance from the daily rows and writes it onto the report card,
        /// creating the card if needed. Call after attendance is saved, so the stored figures on
        /// the sheet stay correct.
        /// </summary>
        public static async Task<AttendanceSummary> SyncToReportCardAsync(
            ApplicationDbContext db, int studentId, string className, string term, string session,
            CancellationToken ct = default)
        {
            var summary = await SummariseAsync(db, studentId, term, session, ct);

            var card = await db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == studentId && c.Term == term && c.Session == session, ct);

            // Signed/published sheets are locked: attendance corrections must not
            // silently rewrite an attested report card.
            if (card != null && card.IsLocked)
                return summary;

            if (card == null)
            {
                card = new ReportCard
                {
                    StudentId = studentId,
                    ClassName = className,
                    Term      = term,
                    Session   = session
                };
                db.ReportCards.Add(card);
            }

            card.DaysSchoolOpened = summary.DaysOpened;
            card.DaysPresent      = summary.DaysPresent;
            card.DaysLate         = summary.DaysLate;
            card.UpdatedAt        = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            return summary;
        }

        /// <summary>
        /// One student's attendance grouped into weeks, newest first. Only the weeks requested
        /// are read, and the grouping happens from the rows fetched.
        /// </summary>
        public static async Task<List<AttendanceWeek>> WeeklyAsync(
            ApplicationDbContext db, int studentId, string term, string session, int weeksBack = 12,
            CancellationToken ct = default)
        {
            var since = WeekStartFor(DateTime.Today).AddDays(-7 * weeksBack);

            var rows = await db.Attendances
                .Where(a => a.StudentId == studentId &&
                            a.Term == term && a.Session == session &&
                            a.WeekStart >= since)
                .OrderByDescending(a => a.Date)
                .ToListAsync(ct);

            return rows
                .GroupBy(a => a.WeekStart)
                .OrderByDescending(g => g.Key)
                .Select(g => new AttendanceWeek
                {
                    WeekStart = g.Key,
                    Present   = g.Count(x => x.Status == "Present"),
                    Late      = g.Count(x => x.Status == "Late"),
                    Absent    = g.Count(x => x.Status == "Absent"),
                    Days      = g.ToDictionary(x => x.Date.Date, x => x.Status)
                })
                .ToList();
        }
    }
}
