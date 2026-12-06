using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DeFirdausPortal.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser>  _userManager;
        private readonly ApplicationDbContext          _db;

        public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, ApplicationDbContext db)
        {
            _signInManager = signInManager;
            _userManager   = userManager;
            _db            = db;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe, string role)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["LoginError"] = "Email and password are required.";
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                await LogAsync(null, email, role, "Failed");
                TempData["LoginError"] = "Invalid email or password.";
                return RedirectToAction("Index", "Home");
            }

            if (!string.Equals(user.Role, role, StringComparison.OrdinalIgnoreCase))
            {
                await LogAsync(user, email, role, "Failed");
                TempData["LoginError"] = "Selected role does not match your account.";
                return RedirectToAction("Index", "Home");
            }

            if (!user.IsActive)
            {
                TempData["LoginError"] = "Your account has been deactivated. Contact the administrator.";
                return RedirectToAction("Index", "Home");
            }

            var result = await _signInManager.PasswordSignInAsync(user, password, rememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                await LogAsync(user, email, user.Role, "Login");
                return RedirectToAction("Index", "Dashboard");
            }

            if (result.IsLockedOut)
            {
                await LogAsync(user, email, user.Role, "LockedOut");
                TempData["LoginError"] = "Account locked due to multiple failed attempts. Try again in 10 minutes.";
                return RedirectToAction("Index", "Home");
            }

            await LogAsync(user, email, role, "Failed");
            TempData["LoginError"] = "Invalid email or password.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null) await LogAsync(user, user.Email!, user.Role, "Logout");
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();

        private async Task LogAsync(ApplicationUser? user, string userName, string role, string action)
        {
            try
            {
                _db.LoginAudits.Add(new LoginAudit
                {
                    UserId    = user?.Id ?? "unknown",
                    UserName  = userName,
                    FullName  = user?.FullName ?? "Unknown",
                    Role      = role,
                    Action    = action,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "",
                    UserAgent = Request.Headers["User-Agent"].ToString(),
                    Timestamp = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }
            catch { /* don't fail login due to audit error */ }
        }
    }
}
