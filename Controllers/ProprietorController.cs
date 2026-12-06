using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Proprietor")]
    public class ProprietorController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProprietorController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents     = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.TotalTeachers     = await _db.Teachers.CountAsync(t => t.IsActive);
            ViewBag.TotalIncome       = await _db.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.TotalExpenses     = await _db.Expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
            ViewBag.TotalSalaries     = await _db.Salaries.Where(s => s.PaymentStatus == "Paid").SumAsync(s => (decimal?)s.NetSalary) ?? 0;
            ViewBag.PendingAdmissions = await _db.AdmissionApplications.CountAsync(a => a.Status == "Pending");
            ViewBag.RecentLogins      = await _db.LoginAudits.OrderByDescending(l => l.Timestamp).Take(10).ToListAsync();
            return View();
        }

        public async Task<IActionResult> Students()
            => View(await _db.Students.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync());

        public async Task<IActionResult> Teachers()
            => View(await _db.Teachers.OrderBy(t => t.LastName).ToListAsync());

        public async Task<IActionResult> FinancialReport(string? term, string? session)
        {
            ViewBag.TotalIncome   = await _db.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.TotalExpenses = await _db.Expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
            ViewBag.TotalSalaries = await _db.Salaries.Where(s => s.PaymentStatus == "Paid").SumAsync(s => (decimal?)s.NetSalary) ?? 0;
            ViewBag.RecentPayments = await _db.Payments.Include(p => p.Student).OrderByDescending(p => p.PaidOn).Take(20).ToListAsync();
            ViewBag.Terms         = Terms.All;
            return View();
        }

        public async Task<IActionResult> Admissions()
            => View(await _db.AdmissionApplications.OrderByDescending(a => a.AppliedAt).ToListAsync());

        public async Task<IActionResult> AttendanceReport(string? className)
        {
            var q = _db.Attendances.Include(a => a.Student).AsQueryable();
            if (!string.IsNullOrWhiteSpace(className)) q = q.Where(a => a.ClassName == className);
            ViewBag.Classes = SchoolClasses.All;
            return View(await q.OrderByDescending(a => a.Date).Take(500).ToListAsync());
        }

        public async Task<IActionResult> LoginAudit()
            => View(await _db.LoginAudits.OrderByDescending(l => l.Timestamp).Take(200).ToListAsync());
    }
}
