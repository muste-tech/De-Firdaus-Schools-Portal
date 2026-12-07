using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// Shared lookups for the student portal and the parent portal.
    ///
    /// Both portals show the same records, so the "which children belong to me", "which session
    /// are we in" and "group attendance into weeks" questions are answered here once instead of
    /// being copied into each controller.
    /// </summary>
    public static class PortalLookup
    {
        /// <summary>
        /// Children linked to a parent account. The link is the parent email stored on the
        /// student record, so one parent login can cover several children.
        /// </summary>
        public static async Task<List<Student>> ChildrenOfAsync(
            ApplicationDbContext db, string? email, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email)) return new List<Student>();

            var address = email.Trim().ToLower();
            return await db.Students
                .Where(s => s.IsActive && s.ParentEmail != null && s.ParentEmail.ToLower() == address)
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .ToListAsync(ct);
        }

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
    }
}
