using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>One bucket of grouped attendance: a day, a week or a whole term.</summary>
    public class AttendanceGroup
    {
        public string Label { get; set; } = "";
        public DateTime SortKey { get; set; }
        public List<AttendanceRecord> Records { get; set; } = new();
        public int Present => Records.Count(r => r.Status == "Present");
        public int Late => Records.Count(r => r.Status == "Late");
        public int Absent => Records.Count(r => r.Status == "Absent");
        public int Total => Records.Count;
        public double Rate => Total == 0 ? 0 : (Present + Late) * 100.0 / Total;
    }

    /// <summary>
    /// Builds the administration attendance views (Day / Week / Term) from the daily rows.
    /// Previously both the Secretary and Proprietor pages dumped up to 500 raw rows into
    /// one flat table — useless for answering “how was attendance last week?”.
    /// One helper serves both controllers so the grouping rules can't drift again.
    /// </summary>
    public static class AttendanceReportHelper
    {
        public const string ViewDay = "day";
        public const string ViewWeek = "week";
        public const string ViewTerm = "term";

        public static string NormaliseView(string? view) =>
            view?.Trim().ToLowerInvariant() switch
            {
                ViewWeek => ViewWeek,
                ViewTerm => ViewTerm,
                _ => ViewDay
            };

        public static async Task<(List<AttendanceRecord> Records, List<AttendanceGroup> Groups, string View)>
            BuildAsync(ApplicationDbContext db, string? className, string? term, string? session, string? view)
        {
            var grouped = NormaliseView(view);

            // Day view is one register at a time; Week/Term views are summaries first,
            // so they may read a little more history without flooding the page.
            var take = grouped == ViewDay ? 500 : 5000;

            var q = db.Attendances.Include(a => a.Student).AsQueryable();
            if (!string.IsNullOrWhiteSpace(className)) q = q.Where(a => a.ClassName == className);
            if (!string.IsNullOrWhiteSpace(term)) q = q.Where(a => a.Term == term);
            if (!string.IsNullOrWhiteSpace(session)) q = q.Where(a => a.Session == session);

            var records = await q.OrderByDescending(a => a.Date).Take(take).ToListAsync();

            Func<AttendanceRecord, DateTime> keyOf;
            Func<AttendanceRecord, string> labelOf;

            switch (grouped)
            {
                case ViewWeek:
                    keyOf = a => a.WeekStart == default ? AttendanceService.WeekStartFor(a.Date) : a.WeekStart;
                    labelOf = a =>
                    {
                        var ws = keyOf(a);
                        var we = ws.AddDays(4); // Mon–Fri school week
                        return ws.Month == we.Month
                            ? $"Week of {ws:ddd dd} – {we:ddd dd MMM yyyy}"
                            : $"Week of {ws:ddd dd MMM} – {we:ddd dd MMM yyyy}";
                    };
                    break;
                case ViewTerm:
                    keyOf = a => a.Date;
                    labelOf = a => string.IsNullOrWhiteSpace(a.Term)
                        ? $"{a.Session} term"
                        : $"{a.Term} · {a.Session}";
                    break;
                default:
                    keyOf = a => a.Date.Date;
                    labelOf = a => a.Date.ToString("ddd, dd MMM yyyy");
                    break;
            }

            var groups = records
                .GroupBy(a => labelOf(a))
                .Select(g => new AttendanceGroup
                {
                    Label = g.Key,
                    SortKey = grouped == ViewTerm ? g.Max(a => a.Date) : g.Max(keyOf),
                    Records = g.OrderBy(a => a.Student != null ? a.Student.LastName : "").ToList()
                })
                .OrderByDescending(g => g.SortKey)
                .ToList();

            // Day view shows everything fetched; Week/Term pages lead with the summary
            // buckets and only expand the newest few days underneath (see the views).
            return (records, groups, grouped);
        }
    }
}
