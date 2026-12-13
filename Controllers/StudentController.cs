using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    /// <summary>
    /// The read-only portal a student signs in to. There are deliberately **no POST actions
    /// here** — a student cannot change anything on this portal; only their teacher can edit
    /// report cards and attendance.
    /// </summary>
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        /// <summary>The signed-in student's record, or null when the account has no profile yet.</summary>
        private async Task<Student?> GetMyStudentAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;
            return await _db.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var student = await GetMyStudentAsync();
            if (student == null) return View("NoProfile");

            ViewBag.Student     = student;
            ViewBag.Attendances = await _db.Attendances.Where(a => a.StudentId == student.Id).OrderByDescending(a => a.Date).Take(10).ToListAsync();

            // Latest published report card, so the student sees the headline result up front.
            var latestCard = await _db.ReportCards
                .Where(c => c.StudentId == student.Id && c.IsPublished)
                .OrderByDescending(c => c.Session).ThenByDescending(c => c.Term)
                .FirstOrDefaultAsync();

            ViewBag.LatestCard = latestCard;

            // Term-to-date attendance, shown as a simple, readable summary.
            var session   = latestCard?.Session ?? await PortalLookup.CurrentSessionAsync(_db, student.Id);
            var term      = latestCard?.Term ?? await PortalLookup.CurrentTermAsync(_db, student.Id, session);
            var summary   = await AttendanceService.SummariseAsync(_db, student.Id, term, session);

            ViewBag.AttendanceTerm    = term;
            ViewBag.AttendanceSession = session;
            ViewBag.AttendanceSummary = summary;

            return View(student);
        }

        [HttpGet]
        public async Task<IActionResult> MyResults(string? term, string? session)
        {
            var student = await GetMyStudentAsync();
            if (student == null) return View("NoProfile");

            var selectedSession = string.IsNullOrWhiteSpace(session)
                ? await PortalLookup.CurrentSessionAsync(_db, student.Id)
                : session;
            var selectedTerm = Terms.All.Contains(term ?? "")
                ? term!
                : await PortalLookup.CurrentTermAsync(_db, student.Id, selectedSession);

            // Only scores on published cards are visible. Draft scores entered by the
            // teacher must not leak to the student through this page — publishing
            // (teacher sign + proprietor countersign) is the gate.
            var publishedForTerm = _db.ReportCards
                .Where(c => c.StudentId == student.Id && c.IsPublished)
                .Select(c => new { c.Term, c.Session });

            var q = _db.Results
                .Where(r => r.StudentId == student.Id && r.Session == selectedSession)
                .Where(r => publishedForTerm.Any(p => p.Term == r.Term && p.Session == r.Session));

            if (!string.IsNullOrWhiteSpace(selectedTerm))
                q = q.Where(r => r.Term == selectedTerm);

            ViewBag.Terms   = Terms.All;
            ViewBag.Term    = selectedTerm;
            ViewBag.Session = selectedSession;
            ViewBag.Student = student;
            return View(await q.OrderBy(r => r.Subject).ToListAsync());
        }

        /// <summary>Published report cards only — drafts stay invisible until the school publishes them.</summary>
        [HttpGet]
        public async Task<IActionResult> ReportCard(string? term, string? session)
        {
            var student = await GetMyStudentAsync();
            if (student == null) return View("NoProfile");

            var cards = await _db.ReportCards
                .Where(c => c.StudentId == student.Id && c.IsPublished)
                .OrderBy(c => c.Session).ThenBy(c => c.Term)
                .ToListAsync();

            var selected = !string.IsNullOrWhiteSpace(term)
                ? cards.FirstOrDefault(c => c.Term == term && (string.IsNullOrWhiteSpace(session) || c.Session == session))
                : null;
            selected ??= cards.LastOrDefault();

            ReportCardView? view = null;
            if (selected != null)
            {
                view = await ReportCardAssembler.BuildAsync(_db, student, selected.Term, selected.Session);

                // Record that the sheet was opened, so the teacher can see who has checked it.
                if (selected.StudentViewedAt == null)
                {
                    await ReportCardAssembler.MarkViewedAsync(_db, student.Id, selected.Term, selected.Session);
                    selected.StudentViewedAt = DateTime.UtcNow;
                }
            }

            ViewBag.Cards    = cards;
            ViewBag.Student  = student;
            ViewBag.Selected = selected;
            return View(view);
        }

        [HttpGet]
        public async Task<IActionResult> MyAttendance(string? term, string? session)
        {
            var student = await GetMyStudentAsync();
            if (student == null) return View("NoProfile");

            var selectedSession = string.IsNullOrWhiteSpace(session)
                ? await PortalLookup.CurrentSessionAsync(_db, student.Id)
                : session;

            // Open on the term that actually has a register, so the portal never shows an
            // empty week grid just because 1st Term hasn't started yet.
            var selectedTerm = Terms.All.Contains(term ?? "")
                ? term!
                : await PortalLookup.CurrentTermAsync(_db, student.Id, selectedSession);

            var records = await _db.Attendances
                .Where(a => a.StudentId == student.Id &&
                            a.Term == selectedTerm && a.Session == selectedSession)
                .OrderByDescending(a => a.Date)
                .Take(200)
                .ToListAsync();

            var present = records.Count(a => a.Status == "Present");
            var late    = records.Count(a => a.Status == "Late");
            var absent  = records.Count(a => a.Status == "Absent");

            ViewBag.Terms      = Terms.All;
            ViewBag.Term       = selectedTerm;
            ViewBag.Session    = selectedSession;
            ViewBag.Student    = student;
            ViewBag.Weeks      = PortalLookup.WeeksFrom(records);
            ViewBag.Months     = PortalLookup.MonthsFrom(records);
            ViewBag.Present    = present;
            ViewBag.Late       = late;
            ViewBag.Absent     = absent;
            ViewBag.DaysOpened = records.Count;
            ViewBag.Rate       = records.Count == 0
                ? 0m
                : Math.Round((present + late) * 100m / records.Count, 1);

            return View(records);
        }
    }
}
