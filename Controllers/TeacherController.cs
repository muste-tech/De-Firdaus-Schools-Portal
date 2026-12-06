using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public TeacherController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        public async Task<IActionResult> Dashboard()
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            ViewBag.Teacher       = teacher;
            ViewBag.AssignedClass = teacher?.AssignedClass ?? "";
            ViewBag.TotalStudents = teacher?.AssignedClass != null ? await _db.Students.CountAsync(s => s.ClassName == teacher.AssignedClass && s.IsActive) : 0;
            ViewBag.TodayDate     = DateTime.Today;
            ViewBag.AlreadyMarked = teacher?.AssignedClass != null && await _db.Attendances.AnyAsync(a => a.ClassName == teacher.AssignedClass && a.Date.Date == DateTime.Today);
            return View();
        }

        // ── Attendance ─────────────────────────────────────────────
        public async Task<IActionResult> MarkAttendance()
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            if (teacher?.AssignedClass == null) { TempData["Error"] = "You have no assigned class."; return RedirectToAction("Dashboard"); }

            var alreadyMarked = await _db.Attendances.AnyAsync(a => a.ClassName == teacher.AssignedClass && a.Date.Date == DateTime.Today);
            if (alreadyMarked) { TempData["Error"] = "Attendance already marked for today."; return RedirectToAction("Dashboard"); }

            var students = await _db.Students.Where(s => s.ClassName == teacher.AssignedClass && s.IsActive).OrderBy(s => s.LastName).ToListAsync();
            ViewBag.Teacher  = teacher;
            ViewBag.Students = students;
            ViewBag.Terms    = Terms.All;
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAttendance(string term, string session, List<int> studentIds, List<string> statuses)
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            if (teacher == null) return Unauthorized();

            for (int i = 0; i < studentIds.Count; i++)
            {
                _db.Attendances.Add(new AttendanceRecord
                {
                    StudentId = studentIds[i], ClassName = teacher.AssignedClass!,
                    Date = DateTime.Today, Status = statuses[i],
                    MarkedBy = user!.FullName, Term = term, Session = session
                });
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = "Attendance marked successfully.";
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> AttendanceHistory(string? term)
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            var q       = _db.Attendances.Include(a => a.Student).Where(a => a.ClassName == teacher!.AssignedClass);
            if (!string.IsNullOrWhiteSpace(term)) q = q.Where(a => a.Term == term);
            ViewBag.Terms   = Terms.All;
            ViewBag.Teacher = teacher;
            return View(await q.OrderByDescending(a => a.Date).ToListAsync());
        }

        // ── Results (Primary) ──────────────────────────────────────
        public async Task<IActionResult> Results(string? term, string? subject)
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            if (teacher?.AssignedClass != null && SchoolClasses.IsSecondary(teacher.AssignedClass))
            { TempData["Info"] = "Secondary results are handled via CBT."; return RedirectToAction("Dashboard"); }

            var students = await _db.Students.Where(s => s.ClassName == teacher!.AssignedClass && s.IsActive).ToListAsync();
            ViewBag.Students = students;
            ViewBag.Teacher  = teacher;
            ViewBag.Terms    = Terms.All;
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveResult(int studentId, string subject, string term, string session, decimal ca1, decimal ca2, decimal exam)
        {
            var user    = await _userManager.GetUserAsync(User);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user!.Id);
            var total   = ca1 + ca2 + exam;
            var grade   = total >= 70 ? "A" : total >= 60 ? "B" : total >= 50 ? "C" : total >= 45 ? "D" : total >= 40 ? "E" : "F";
            var remark  = total >= 70 ? "Excellent" : total >= 60 ? "Very Good" : total >= 50 ? "Good" : total >= 40 ? "Pass" : "Fail";

            var existing = await _db.Results.FirstOrDefaultAsync(r => r.StudentId == studentId && r.Subject == subject && r.Term == term && r.Session == session);
            if (existing != null)
            { existing.CA1 = ca1; existing.CA2 = ca2; existing.Exam = exam; existing.Total = total; existing.Grade = grade; existing.Remark = remark; }
            else
            { _db.Results.Add(new Result { StudentId = studentId, Subject = subject, ClassName = teacher!.AssignedClass!, Term = term, Session = session, CA1 = ca1, CA2 = ca2, Exam = exam, Total = total, Grade = grade, Remark = remark, EnteredBy = user!.FullName }); }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Result saved.";
            return RedirectToAction("Results");
        }

    }
}
