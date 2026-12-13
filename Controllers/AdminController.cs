using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    /// <summary>
    /// Admin home for an attendance + report-card portal. Finance, admissions,
    /// notices, salary, expenses and audit screens have been removed — the only
    /// things left are the dashboard, students, teachers and class assignments.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminController(ApplicationDbContext db) { _db = db; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.TotalTeachers = await _db.Teachers.CountAsync(t => t.IsActive);
            ViewBag.ReportCards   = await _db.ReportCards.CountAsync();
            ViewBag.TodayAttendance = await _db.Attendances.CountAsync(a => a.Date.Date == DateTime.Today);
            return View();
        }

        // Account management lives in UsersController (Create Teacher only), shared
        // by Admin, Proprietor and Secretary.
        public IActionResult Users() => RedirectToAction("Index", "Users");

        // There is now ONE student form (Students/Form), shared with the Secretary
        // and Proprietor. This old route just forwards to it so existing links work.
        public IActionResult EnrollStudent() => RedirectToAction("Form", "Students");

        public async Task<IActionResult> StudentsList()
        {
            var students = await _db.Students.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync();
            return View(students);
        }

        // The page itself is shared with the Secretary and Proprietor, so it lives in
        // ClassAssignmentsController. Keep this route as a redirect for old links.
        public IActionResult ClassAssignments() => RedirectToAction("Index", "ClassAssignments");
    }
}
