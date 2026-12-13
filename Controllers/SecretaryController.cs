using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    /// <summary>
    /// Secretary home for an attendance + report-card portal. Payments, salary,
    /// expenses, admissions, notices and finance reports have been removed —
    /// students, grouped attendance reports and class assignments are what remain.
    /// </summary>
    [Authorize(Roles = "Secretary,Admin")]
    public class SecretaryController : Controller
    {
        private readonly ApplicationDbContext _db;

        public SecretaryController(ApplicationDbContext db) { _db = db; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents   = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.TotalTeachers   = await _db.Teachers.CountAsync(t => t.IsActive);
            ViewBag.ReportCards     = await _db.ReportCards.CountAsync();
            ViewBag.TodayAttendance = await _db.Attendances.CountAsync(a => a.Date.Date == DateTime.Today);
            return View();
        }

        // ── Students ───────────────────────────────────────────────
        public async Task<IActionResult> Students(string? search, string? className)
        {
            var q = _db.Students.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(s => s.FirstName.Contains(search) || s.LastName.Contains(search) || s.AdmissionNo.Contains(search));
            if (!string.IsNullOrWhiteSpace(className))
                q = q.Where(s => s.ClassName == className);
            ViewBag.Search    = search;
            ViewBag.ClassName = className;
            ViewBag.Classes   = SchoolClasses.All;
            return View(await q.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync());
        }

        // One shared student form lives in StudentsController.Form. These old
        // routes forward there so existing links/bookmarks keep working.
        public IActionResult CreateStudent() => RedirectToAction("Form", "Students");

        public async Task<IActionResult> StudentDetails(int id)
        {
            var s = await _db.Students.Include(x => x.Attendances).FirstOrDefaultAsync(x => x.Id == id);
            return s == null ? NotFound() : View(s);
        }

        public IActionResult EditStudent(int id) => RedirectToAction("Form", "Students", new { id });

        // ── Attendance Report ──────────────────────────────────────
        // Grouped by day / week / term (see AttendanceReportHelper) instead of one
        // flat dump of every row. The Proprietor page uses the same helper.
        public async Task<IActionResult> AttendanceReport(string? className, string? term, string? session, string? view)
        {
            var (records, groups, groupedView) = await AttendanceReportHelper.BuildAsync(_db, className, term, session, view);
            ViewBag.Classes        = SchoolClasses.All;
            ViewBag.Terms          = Terms.All;
            ViewBag.SelectedClass  = className;
            ViewBag.SelectedTerm   = term;
            ViewBag.SelectedSession = session;
            ViewBag.View           = groupedView;
            ViewBag.Groups         = groups;
            ViewBag.Sessions       = await _db.Attendances
                .Where(a => a.Session != "").Select(a => a.Session).Distinct().OrderByDescending(s => s).Take(10).ToListAsync();
            return View(records);
        }
    }
}
