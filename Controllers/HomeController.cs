using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public HomeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            if (_env.IsDevelopment())
                ViewBag.DemoAccounts = await DemoAccountsAsync();

            return View();
        }

        /// <summary>
        /// Development helper: the demo accounts that exist right now, with the shared demo
        /// password, so each portal (staff, teacher, student) can be tried quickly.
        /// Never listed outside Development, and only real rows are shown.
        /// </summary>
        private async Task<List<(string Role, string Email, string Name, string Password)>> DemoAccountsAsync()
        {
            const string demoDomain = "@demo.defirdaus.local";

            var users = await _userManager.Users
                .Where(u => u.Email != null && u.Email.EndsWith(demoDomain) && u.IsActive)
                .OrderBy(u => u.Role).ThenBy(u => u.Email)
                .ToListAsync();

            var order = new[] { Roles.Secretary, Roles.Teacher, Roles.Student };

            // One row per role keeps the panel short: the first account of each kind
            // (the advertised demo student, the demo secretary, and so on).
            return users
                .Where(u => order.Contains(u.Role))
                .GroupBy(u => u.Role)
                .OrderBy(g => Array.IndexOf(order, g.Key))
                .Select(g => g.OrderBy(u => u.Email).First())
                .Select(u => (u.Role, u.Email!, u.FullName, DemoDataSeeder.DemoPassword))
                .ToList();
        }

        // Admissions are paused for now — the public admissions pages/actions were removed.
        // This portal currently serves attendance and report cards only.

        public IActionResult Error() => View();

        /// <summary>Rendered for unknown URLs and for access failures, instead of a blank page.</summary>
        public IActionResult NotFound(int? code)
        {
            ViewBag.StatusCode = code ?? 404;
            return View();
        }
    }
}
