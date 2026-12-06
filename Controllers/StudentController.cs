using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        private async Task<Student?> GetStudentAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return await _db.Students.FirstOrDefaultAsync(s => s.UserId == user!.Id);
        }

        public async Task<IActionResult> Dashboard()
        {
            var student = await GetStudentAsync();
            if (student == null) return RedirectToAction("Index", "Home");
            ViewBag.Payments    = await _db.Payments.Where(p => p.StudentId == student.Id).OrderByDescending(p => p.PaidOn).Take(5).ToListAsync();
            ViewBag.Attendances = await _db.Attendances.Where(a => a.StudentId == student.Id).OrderByDescending(a => a.Date).Take(10).ToListAsync();
            ViewBag.Notices     = await _db.Notices.Where(n => n.IsActive && (n.Target == "All" || n.Target == "Students")).OrderByDescending(n => n.CreatedAt).Take(5).ToListAsync();
            return View(student);
        }

        public async Task<IActionResult> MyResults(string? term, string? session)
        {
            var student = await GetStudentAsync();
            if (student == null) return RedirectToAction("Index", "Home");
            IEnumerable<object> results;
            if (SchoolClasses.IsSecondary(student.ClassName))
            {
                var q = _db.CbtResults.Where(r => r.StudentId == student.Id);
                if (!string.IsNullOrWhiteSpace(term))    q = q.Where(r => r.Term == term);
                if (!string.IsNullOrWhiteSpace(session)) q = q.Where(r => r.Session == session);
                results = await q.OrderByDescending(r => r.SubmittedAt).ToListAsync<object>();
                ViewBag.IsCbt = true;
            }
            else
            {
                var q = _db.Results.Where(r => r.StudentId == student.Id);
                if (!string.IsNullOrWhiteSpace(term))    q = q.Where(r => r.Term == term);
                if (!string.IsNullOrWhiteSpace(session)) q = q.Where(r => r.Session == session);
                results = await q.OrderBy(r => r.Subject).ToListAsync<object>();
                ViewBag.IsCbt = false;
            }
            ViewBag.Terms   = Terms.All;
            ViewBag.Student = student;
            return View(results);
        }

        public async Task<IActionResult> MyAttendance(string? term)
        {
            var student = await GetStudentAsync();
            if (student == null) return NotFound();
            var q = _db.Attendances.Where(a => a.StudentId == student.Id);
            if (!string.IsNullOrWhiteSpace(term)) q = q.Where(a => a.Term == term);
            ViewBag.Terms      = Terms.All;
            ViewBag.Student    = student;
            ViewBag.Present    = await q.CountAsync(a => a.Status == "Present");
            ViewBag.Absent     = await q.CountAsync(a => a.Status == "Absent");
            ViewBag.Late       = await q.CountAsync(a => a.Status == "Late");
            return View(await q.OrderByDescending(a => a.Date).ToListAsync());
        }

        public async Task<IActionResult> MyPayments()
        {
            var student = await GetStudentAsync();
            if (student == null) return NotFound();
            return View(await _db.Payments.Include(p => p.Instalments).Where(p => p.StudentId == student.Id).OrderByDescending(p => p.PaidOn).ToListAsync());
        }

        // ── CBT Exam Temporarily Disabled ───────────────────────────
        // Teachers will enter results directly. CBT exam taking will be enabled later.
        
        public async Task<IActionResult> PastQuestions()
        {
            var student = await GetStudentAsync();
            if (student == null) return NotFound();
            
            // Show approved questions for revision during revision period
            var questions = await _db.CbtQuestions.Where(q => q.ClassName == student.ClassName && q.IsApproved).ToListAsync();
            ViewBag.Student = student;
            return View(questions);
        }
    }
}
