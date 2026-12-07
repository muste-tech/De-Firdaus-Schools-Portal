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
    /// The single read-only portal used by both students and parents.
    ///
    /// A student sees their own record. A parent logs in with their own account and reaches the
    /// portal through their child, matched by the parent email on the student record, so one
    /// login can cover several children. There are deliberately **no POST actions here** —
    /// nothing on this portal can be changed by a student or a parent.
    /// </summary>
    [Authorize(Roles = "Student,Parent")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        private async Task<ApplicationUser?> GetUserAsync() => await _userManager.GetUserAsync(User);

        /// <summary>The signed-in student's own record (null for a parent account).</summary>
        private async Task<Student?> GetOwnStudentAsync(ApplicationUser? user)
        {
            if (user == null) return null;
            return await _db.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
        }

        /// <summary>
        /// Resolves who the portal is showing and stashes the switcher data for the view.
        ///
        /// A student always gets their own record. A parent gets their child — the one requested,
        /// or the first child on the account. Returns null when a parent has no linked child.
        /// </summary>
        private async Task<Student?> ResolveStudentAsync(int? childId = null)
        {
            var user = await GetUserAsync();
            if (user == null) return null;

            if (User.IsInRole(Roles.Parent))
            {
                var children = await PortalLookup.ChildrenOfAsync(_db, user.Email);
                ViewBag.Children = children;
                ViewBag.IsParent = true;
                return children.FirstOrDefault(c => c.Id == childId) ?? children.FirstOrDefault();
            }

            var me = await GetOwnStudentAsync(user);
            ViewBag.Children = me == null ? new List<Student>() : new List<Student> { me };
            ViewBag.IsParent = false;
            return me;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard(int? childId)
        {
            var student = await ResolveStudentAsync(childId);
            if (student == null) return View("NoChildren");

            ViewBag.Student     = student;
            ViewBag.IsParent    = (bool)(ViewBag.IsParent ?? false);
            ViewBag.Children    = ViewBag.Children ?? new List<Student>();
            ViewBag.Payments    = await _db.Payments.Where(p => p.StudentId == student.Id).OrderByDescending(p => p.PaidOn).Take(5).ToListAsync();
            ViewBag.Attendances = await _db.Attendances.Where(a => a.StudentId == student.Id).OrderByDescending(a => a.Date).Take(10).ToListAsync();
            ViewBag.Notices     = await _db.Notices
                .Where(n => n.IsActive && (n.Target == "All" || n.Target == "Students" || n.Target == "Parents"))
                .OrderByDescending(n => n.CreatedAt).Take(5).ToListAsync();

            // Latest published report card, so the parent sees the headline result on the dashboard.
            var latestCard = await _db.ReportCards
                .Where(c => c.StudentId == student.Id && c.IsPublished)
                .OrderByDescending(c => c.Session).ThenByDescending(c => c.Term)
                .FirstOrDefaultAsync();
            ViewBag.LatestCard = latestCard;

            return View(student);
        }

        [HttpGet]
        public async Task<IActionResult> MyResults(int? childId, string? term, string? session)
        {
            var student = await ResolveStudentAsync(childId);
            if (student == null) return View("NoChildren");

            var q = _db.Results.Where(r => r.StudentId == student.Id);
            if (!string.IsNullOrWhiteSpace(term))    q = q.Where(r => r.Term == term);
            if (!string.IsNullOrWhiteSpace(session)) q = q.Where(r => r.Session == session);

            ViewBag.Terms   = Terms.All;
            ViewBag.Student = student;
            return View(await q.OrderBy(r => r.Subject).ToListAsync());
        }

        /// <summary>Published report cards only — drafts stay invisible until the school publishes them.</summary>
        [HttpGet]
        public async Task<IActionResult> ReportCard(int? childId, string? term, string? session)
        {
            var student = await ResolveStudentAsync(childId);
            if (student == null) return View("NoChildren");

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

                // Record that this sheet was opened, so the teacher can see who has checked it.
                var byParent = User.IsInRole(Roles.Parent);
                if ((byParent && selected.ParentViewedAt == null) || (!byParent && selected.StudentViewedAt == null))
                {
                    await ReportCardAssembler.MarkViewedAsync(_db, student.Id, selected.Term, selected.Session, byParent);
                    if (byParent) selected.ParentViewedAt = DateTime.UtcNow;
                    else          selected.StudentViewedAt = DateTime.UtcNow;
                }
            }

            ViewBag.Cards     = cards;
            ViewBag.Student   = student;
            ViewBag.Selected  = selected;
            return View(view);
        }

        [HttpGet]
        public async Task<IActionResult> MyAttendance(int? childId, string? term, string? session)
        {
            var student = await ResolveStudentAsync(childId);
            if (student == null) return View("NoChildren");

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

            // Weeks are grouped from the rows already fetched — no extra query per week.
            var weeks = PortalLookup.WeeksFrom(records);

            var present = records.Count(a => a.Status == "Present");
            var late    = records.Count(a => a.Status == "Late");
            var absent  = records.Count(a => a.Status == "Absent");

            ViewBag.Terms      = Terms.All;
            ViewBag.Term       = selectedTerm;
            ViewBag.Session    = selectedSession;
            ViewBag.Student    = student;
            ViewBag.Weeks      = weeks;
            ViewBag.Present    = present;
            ViewBag.Late       = late;
            ViewBag.Absent     = absent;
            ViewBag.DaysOpened = records.Count;
            ViewBag.Rate       = records.Count == 0
                ? 0m
                : Math.Round((present + late) * 100m / records.Count, 1);
            return View(records);
        }

        [HttpGet]
        public async Task<IActionResult> MyPayments(int? childId)
        {
            var student = await ResolveStudentAsync(childId);
            if (student == null) return View("NoChildren");

            ViewBag.Student = student;
            return View(await _db.Payments
                .Include(p => p.Instalments)
                .Where(p => p.StudentId == student.Id)
                .OrderByDescending(p => p.PaidOn)
                .ToListAsync());
        }
    }
}
