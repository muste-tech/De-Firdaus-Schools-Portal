using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    /// <summary>
    /// Teacher accounts only. Admin, Proprietor and Secretary share this screen, but
    /// "Create" here creates a <b>Teacher</b> and nothing else — there is deliberately
    /// no role choice any more.
    ///
    /// Rules enforced here (and not just hidden in the UI):
    ///  • There is exactly one Admin, one Proprietor and one Secretary. Those accounts can
    ///    never be duplicated, created here, or deleted.
    ///  • Students are enrolled on the shared student form (Students/Form), never here.
    ///  • A student can never create an account of any kind.
    /// </summary>
    [Authorize(Roles = "Admin,Proprietor,Secretary")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        /// <summary>Roles that may only ever have a single account.</summary>
        private static readonly string[] SingletonRoles = { Roles.Admin, Roles.Proprietor, Roles.Secretary };

        /// <summary>The only role this screen may ever create.</summary>
        private const string CreatableRole = Roles.Teacher;

        private static bool IsSingleton(string role) =>
            SingletonRoles.Contains(role, StringComparer.OrdinalIgnoreCase);

        // ── Teachers list (create-account screen's home) ───────────
        // This page is the Teachers page: it lists teacher accounts, and
        // "Create Teacher" above it is the only creation. Other roles'
        // accounts (the singletons, students) belong on their own pages.
        public async Task<IActionResult> Index(string? search)
        {
            var q = _userManager.Users.Where(u => u.Role == Roles.Teacher);

            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(u => u.FullName.Contains(search) || (u.Email != null && u.Email.Contains(search)));

            ViewBag.Search  = search;

            // Which singleton roles already exist — drives the Create screen.
            ViewBag.ExistingSingletons = await _db.Users
                .Where(u => SingletonRoles.Contains(u.Role))
                .Select(u => u.Role)
                .ToListAsync();

            ViewBag.Classes = SchoolClasses.All;

            return View(await q.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync());
        }

        // ── Create ─────────────────────────────────────────────────
        public async Task<IActionResult> Create()
        {
            await PrepareCreateViewAsync();
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string fullName, string email, string role, string? password, string? confirmPassword, string? phone,
            string? className)
        {
            await PrepareCreateViewAsync();

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            { TempData["Error"] = "Name and email are required."; return View(); }

            // Create means Create Teacher — whatever role was posted, it is forced.
            // (A student belongs on the shared student form; the singletons are seeded.)
            role = CreatableRole;

            if (await _userManager.FindByEmailAsync(email) != null)
            { TempData["Error"] = "That email address is already in use."; return View(); }

            if (!string.IsNullOrWhiteSpace(password))
            {
                if (password.Length < PasswordHelper.MinLength)
                { TempData["Error"] = $"Password must be at least {PasswordHelper.MinLength} characters — pick something the person can remember."; return View(); }
                if (!string.Equals(password, confirmPassword ?? "", StringComparison.Ordinal))
                { TempData["Error"] = "The password and its confirmation don't match."; return View(); }
            }

            // Blank = the office ticked “make a memorable one for me” (or left it
            // empty by mistake on a staff account). Shown once, must-change on login.
            var generated = string.IsNullOrWhiteSpace(password);
            if (generated)
                password = PasswordHelper.GenerateMemorablePassword();

            var user = new ApplicationUser
            {
                FullName       = fullName.Trim(),
                UserName       = email.Trim(),
                Email          = email.Trim(),
                Role           = role,
                PhoneNumber    = phone,
                IsActive       = true,
                EmailConfirmed = true,
                // A generated password must be replaced at first sign-in.
                MustChangePassword = generated
            };

            var result = await _userManager.CreateAsync(user, password!);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
                await PrepareCreateViewAsync();
                return View();
            }

            await _userManager.AddToRoleAsync(user, role);

            // Teacher profile (this screen creates teachers only).
            var count = await _db.Teachers.CountAsync();
            var teacher = new Teacher
            {
                UserId      = user.Id,
                StaffNo     = $"DFES-STF-{(count + 1):D3}",
                FirstName   = fullName.Split(' ')[0],
                LastName    = fullName.Split(' ').Last(),
                PhoneNumber = phone ?? "",
                DateJoined  = DateTime.Today,
                IsActive    = true
            };
            _db.Teachers.Add(teacher);
            await _db.SaveChangesAsync();

            // An optional class can be set at creation time, saving the office a second trip.
            if (!string.IsNullOrWhiteSpace(className) && SchoolClasses.All.Contains(className))
            {
                teacher.AssignedClass = className;
                _db.TeacherClasses.Add(new TeacherClass { TeacherId = teacher.Id, ClassName = className });
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = generated
                ? $"Teacher account created for {fullName}. Password: {password} — share this once, then ask them to change it."
                : $"Teacher account created for {fullName}.";
            return RedirectToAction(nameof(Index));
        }

        // ── Delete ─────────────────────────────────────────────────
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // The three school-wide accounts are permanent.
            if (IsSingleton(user.Role))
            {
                TempData["Error"] = $"The {user.Role} account cannot be deleted — the school must always have one.";
                return RedirectToAction(nameof(Index));
            }

            // You cannot delete your own account.
            var me = await _userManager.GetUserAsync(User);
            if (me != null && me.Id == user.Id)
            {
                TempData["Error"] = "You cannot delete the account you are signed in with.";
                return RedirectToAction(nameof(Index));
            }

            // Remove the profile first so attendance/results follow the right cascade.
            if (user.Role == Roles.Teacher)
            {
                var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user.Id);
                if (teacher != null)
                {
                    var assignments = await _db.TeacherClasses.Where(c => c.TeacherId == teacher.Id).ToListAsync();
                    _db.TeacherClasses.RemoveRange(assignments);
                    _db.Teachers.Remove(teacher);
                }
            }
            else if (user.Role == Roles.Student)
            {
                var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (student != null) _db.Students.Remove(student);
            }

            await _db.SaveChangesAsync();

            var name = user.FullName;
            var result = await _userManager.DeleteAsync(user);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"{name} deleted."
                : string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ── Activate / deactivate ──────────────────────────────────
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (IsSingleton(user.Role) && user.IsActive)
            {
                TempData["Error"] = $"The {user.Role} account cannot be deactivated.";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = $"{user.FullName} {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction(nameof(Index));
        }

        // ── Reset password ─────────────────────────────────────────
        /// <summary>
        /// Staff reset a teacher's or student's password. The three school-wide accounts
        /// (Admin, Proprietor, Secretary) are not resettable from here.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string? newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (IsSingleton(user.Role))
            {
                TempData["Error"] = $"The {user.Role} password cannot be changed here. Use 'reset-password' on the server.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length < PasswordHelper.MinLength)
            {
                TempData["Error"] = $"That password is too short — use at least {PasswordHelper.MinLength} characters the person can remember, or leave it blank to generate an easy-to-say one.";
                return RedirectToAction(nameof(Index));
            }

            var generated = string.IsNullOrWhiteSpace(newPassword);
            newPassword ??= PasswordHelper.GenerateMemorablePassword();

            var token  = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            // A staff-issued password is only a temporary one: force a change at
            // next sign-in (also invalidates any existing sessions via the stamp).
            if (result.Succeeded)
            {
                user.MustChangePassword = true;
                await _userManager.UpdateAsync(user);
            }

            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Password reset for {user.Email}." + (generated ? $" New password: {newPassword}" : "")
                : string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ── Assign a class ─────────────────────────────────────────
        /// <summary>
        /// Puts a teacher in charge of a class. Staff can do this from the Users screen without
        /// going through the Admin-only Class Assignments page.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignClass(string id, string? className)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.Role != Roles.Teacher) return NotFound();

            if (string.IsNullOrWhiteSpace(className) || !SchoolClasses.All.Contains(className))
            {
                TempData["Error"] = "Choose a valid class.";
                return RedirectToAction(nameof(Index), new { });
            }

            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user.Id);
            if (teacher == null)
            {
                TempData["Error"] = "That account has no teacher profile.";
                return RedirectToAction(nameof(Index), new { });
            }

            if (!await _db.TeacherClasses.AnyAsync(c => c.TeacherId == teacher.Id && c.ClassName == className))
            {
                _db.TeacherClasses.Add(new TeacherClass { TeacherId = teacher.Id, ClassName = className });
                await _db.SaveChangesAsync();
            }

            // The first class assigned is also the teacher's default class.
            if (string.IsNullOrWhiteSpace(teacher.AssignedClass))
            {
                teacher.AssignedClass = className;
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = $"{user.FullName} assigned to {className}.";
            return RedirectToAction(nameof(Index), new { });
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> UnassignClass(string id, string className)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.Role != Roles.Teacher) return NotFound();

            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user.Id);
            if (teacher == null) return NotFound();

            var link = await _db.TeacherClasses.FirstOrDefaultAsync(c => c.TeacherId == teacher.Id && c.ClassName == className);
            if (link != null)
            {
                _db.TeacherClasses.Remove(link);
                await _db.SaveChangesAsync();
            }

            if (teacher.AssignedClass == className)
            {
                teacher.AssignedClass = await _db.TeacherClasses
                    .Where(c => c.TeacherId == teacher.Id && c.ClassName != className)
                    .Select(c => c.ClassName)
                    .FirstOrDefaultAsync() ?? "";
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = $"{user.FullName} removed from {className}.";
            return RedirectToAction(nameof(Index), new { });
        }

        // ── Helpers ────────────────────────────────────────────────
        /// <summary>Teacher-only create: no role choice to prepare any more.</summary>
        private async Task PrepareCreateViewAsync()
        {
            ViewBag.AllowedRoles = new List<string> { CreatableRole };
            ViewBag.ExistingSingletons = await _db.Users
                .Where(u => SingletonRoles.Contains(u.Role))
                .Select(u => u.Role)
                .ToListAsync();
            ViewBag.Classes = SchoolClasses.All;
        }

        private static string GenerateStaffPassword()
            => PasswordHelper.GenerateMemorablePassword();
    }
}
