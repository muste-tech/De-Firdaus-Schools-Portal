using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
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
                await LogAsync(null, email, role ?? "", "Failed");
                TempData["LoginError"] = "Invalid email or password.";
                return RedirectToAction("Index", "Home");
            }

            // Administration accounts (Admin, Proprietor, Secretary) are singletons —
            // exactly one exists per role — so their role is chosen automatically from
            // the account and the picked role is ignored for them. Teacher/Student
            // logins still require the matching role card.
            if (IsAdministrationRole(user.Role))
                role = user.Role;
            else if (string.IsNullOrWhiteSpace(role) || !RoleMatches(user.Role, role))
            {
                await LogAsync(user, email, role ?? "", "Failed");
                TempData["LoginError"] = "Selected role does not match your account. Choose Teacher or Student as it matches your account.";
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
                // Temporary/generated password? They must replace it before
                // seeing anything else in the portal.
                if (user.MustChangePassword)
                    return RedirectToAction(nameof(ChangePassword));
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

        // ── Change password (self-service) ─────────────────────────

        /// <summary>
        /// Every signed-in user can change their own password here. Users whose account
        /// was issued a generated password are sent straight here after sign-in and
        /// stay here until they choose their own.
        /// </summary>
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            ViewBag.MustChange = user.MustChangePassword;
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            ViewBag.MustChange = user.MustChangePassword;

            if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Error"] = "Enter your current password and a new password.";
                return View();
            }

            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            {
                TempData["Error"] = "The new password and its confirmation don't match.";
                return View();
            }

            if (string.Equals(newPassword, currentPassword, StringComparison.Ordinal))
            {
                TempData["Error"] = "Your new password must be different from the current one.";
                return View();
            }

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return View();
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            // Refresh the sign-in cookie so the session stays valid under the new
            // security stamp, instead of being signed out mid-flow.
            await _signInManager.RefreshSignInAsync(user);

            await LogAsync(user, user.Email!, user.Role, "PasswordChanged");

            TempData["Success"] = "Your password has been changed.";
            return RedirectToAction("Index", "Dashboard");
        }

        /// <summary>
        /// Singleton administration roles: exactly one account each (Admin,
        /// Proprietor, Secretary), so the email alone identifies them and the
        /// role is auto-chosen at login — no card to pick.
        /// </summary>
        private static bool IsAdministrationRole(string accountRole) =>
            string.Equals(accountRole, Roles.Admin, StringComparison.OrdinalIgnoreCase)
            || string.Equals(accountRole, Roles.Proprietor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(accountRole, Roles.Secretary, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Teacher/Student logins only succeed when the role picked matches the
        /// account. This stops a Teacher signing in through the Student option,
        /// and so on.
        /// </summary>
        private static bool RoleMatches(string accountRole, string selectedRole) =>
            string.Equals(accountRole, selectedRole, StringComparison.OrdinalIgnoreCase);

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
