using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// Shared lookups for the student portal.
    ///
    /// The portal asks the same "which session are we in", "which term should open" and
    /// "group attendance into weeks" questions on several pages, so they are answered here once
    /// instead of being copied into each controller.
    /// </summary>
    public static class PortalLookup
    {
        /// <summary>
        /// The session a student's newest report card or attendance belongs to, falling back to
        /// the academic session that contains today.
        /// </summary>
        public static async Task<string> CurrentSessionAsync(
            ApplicationDbContext db, int studentId, CancellationToken ct = default)
        {
            var fromCard = await db.ReportCards
                .Where(c => c.StudentId == studentId)
                .OrderByDescending(c => c.Session)
                .Select(c => c.Session)
                .FirstOrDefaultAsync(ct);

            if (!string.IsNullOrWhiteSpace(fromCard)) return fromCard;

            var fromAttendance = await db.Attendances
                .Where(a => a.StudentId == studentId)
                .OrderByDescending(a => a.Date)
                .Select(a => a.Session)
                .FirstOrDefaultAsync(ct);

            if (!string.IsNullOrWhiteSpace(fromAttendance)) return fromAttendance;

            return SessionFor(DateTime.Now);
        }

        /// <summary>
        /// The term to open by default: the newest term this student actually has a register
        /// for, so the portal never lands on an empty week-by-week grid.
        /// </summary>
        public static async Task<string> CurrentTermAsync(
            ApplicationDbContext db, int studentId, string session, CancellationToken ct = default)
        {
            var terms = await db.Attendances
                .Where(a => a.StudentId == studentId && a.Session == session)
                .Select(a => a.Term)
                .Distinct()
                .ToListAsync(ct);

            // Terms.All is ordered, so the last match is the most recent term with data.
            for (var i = Terms.All.Length - 1; i >= 0; i--)
                if (terms.Contains(Terms.All[i])) return Terms.All[i];

            return Terms.First;
        }

        /// <summary>The academic session (September–August) that contains <paramref name="date"/>.</summary>
        public static string SessionFor(DateTime date)
        {
            var start = date.Month >= 9 ? date.Year : date.Year - 1;
            return $"{start}/{start + 1}";
        }

        /// <summary>
        /// The school's current term for a date: 1st Term Sep–Dec, 2nd Term Jan–Apr,
        /// 3rd Term May–Aug. Used to default a NEW attendance register so it lands in
        /// the term the school is actually in, instead of always 1st Term.
        /// </summary>
        public static string CurrentSchoolTerm(DateTime date) => date.Month switch
        {
            >= 9 => Terms.First,
            >= 5 => Terms.Third,
            _    => Terms.Second
        };

        /// <summary>
        /// Groups already-fetched attendance rows into weeks, newest first. Done in memory so
        /// the weekly view costs no extra query per week.
        /// </summary>
        public static List<AttendanceWeek> WeeksFrom(IEnumerable<AttendanceRecord> records)
            => records
                .GroupBy(a => a.WeekStart == default ? AttendanceService.WeekStartFor(a.Date) : a.WeekStart)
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

        /// <summary>
        /// Groups already-fetched attendance rows by calendar month, newest first, with the
        /// counts a student can read at a glance.
        /// </summary>
        public static List<AttendanceMonth> MonthsFrom(IEnumerable<AttendanceRecord> records)
            => records
                .GroupBy(a => new DateTime(a.Date.Year, a.Date.Month, 1))
                .OrderByDescending(g => g.Key)
                .Select(g => new AttendanceMonth
                {
                    MonthStart = g.Key,
                    Present    = g.Count(x => x.Status == "Present"),
                    Late       = g.Count(x => x.Status == "Late"),
                    Absent     = g.Count(x => x.Status == "Absent"),
                    Marked     = g.Count()
                })
                .ToList();
    }
}
