using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DeFirdausPortal.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public DashboardController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            return user.Role switch
            {
                Roles.Admin      => RedirectToAction("Dashboard", "Admin"),
                Roles.Proprietor => RedirectToAction("Dashboard", "Proprietor"),
                Roles.Secretary  => RedirectToAction("Dashboard", "Secretary"),
                Roles.Teacher    => RedirectToAction("Dashboard", "Teacher"),
                Roles.Student    => RedirectToAction("Dashboard", "Student"),
                Roles.Parent     => RedirectToAction("Dashboard", "Student"),
                _                => RedirectToAction("Index", "Home")
            };
        }
    }
}
