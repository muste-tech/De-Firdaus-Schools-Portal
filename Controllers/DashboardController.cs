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

            // Route by the account's REAL Identity roles first (the claims issued at
            // sign-in) — never by the stored Role string alone, and never defaulting
            // to the Student dashboard. The stored role is only a fallback, and an
            // unrecognised account goes back to the sign-in page instead of anywhere.
            if (User.IsInRole(Roles.Admin))      return RedirectToAction("Dashboard", "Admin");
            if (User.IsInRole(Roles.Proprietor)) return RedirectToAction("Dashboard", "Proprietor");
            if (User.IsInRole(Roles.Secretary))  return RedirectToAction("Dashboard", "Secretary");
            if (User.IsInRole(Roles.Teacher))    return RedirectToAction("Dashboard", "Teacher");
            if (User.IsInRole(Roles.Student))    return RedirectToAction("Dashboard", "Student");

            return user.Role switch
            {
                Roles.Admin      => RedirectToAction("Dashboard", "Admin"),
                Roles.Proprietor => RedirectToAction("Dashboard", "Proprietor"),
                Roles.Secretary  => RedirectToAction("Dashboard", "Secretary"),
                Roles.Teacher    => RedirectToAction("Dashboard", "Teacher"),
                Roles.Student    => RedirectToAction("Dashboard", "Student"),
                _                => RedirectToAction("Index", "Home")
            };
        }
    }
}
