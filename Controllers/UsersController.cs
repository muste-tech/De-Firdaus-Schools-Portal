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
    /// Account management for staff. Admin, Proprietor and Secretary share this screen.
    ///
    /// Rules enforced here (and not just hidden in the UI):
    ///  • There is exactly one Admin, one Proprietor and one Secretary. Those accounts can
    ///    never be duplicated, and they cannot be deleted.
    ///  • Teachers and Students can be created and deleted freely by staff.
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

        /// <summary>Roles that can be created and deleted at will.</summary>
        private static readonly string[] RepeatableRoles = { Roles.Teacher, Roles.Student };

        private static bool IsSingleton(string role) =>
            SingletonRoles.Contains(role, StringComparer.OrdinalIgnoreCase);

        // ── List ───────────────────────────────────────────────────
        public async Task<IActionResult> Index(string? role, string? search)
        {
            var q = _userManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(role))
                q = q.Where(u => u.Role == role);
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(u => u.FullName.Contains(search) || (u.Email != null && u.Email.Contains(search)));

            ViewBag.Role    = role;
            ViewBag.Search  = search;
            ViewBag.Roles   = new[] { Roles.Admin, Roles.Proprietor, Roles.Secretary, Roles.Teacher, Roles.Student, Roles.Parent };

            // Which singleton roles already exist — drives the Create screen.
            ViewBag.ExistingSingletons = await _db.Users
                .Where(u => SingletonRoles.Contains(u.Role))
                .Select(u => u.Role)
                .ToListAsync();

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
            string fullName, string email, string role, string? password, string? phone,
            string? className)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            { TempData["Error"] = "Name and email are required."; await PrepareCreateViewAsync(); return View(); }

            if (string.IsNullOrWhiteSpace(role) || !ViewBag.AllowedRoles.Contains(role))
            { TempData["Error"] = "Choose a valid role."; await PrepareCreateViewAsync(); return View(); }

            if (await _userManager.FindByEmailAsync(email) != null)
            { TempData["Error"] = "That email address is already in use."; await PrepareCreateViewAsync(); return View(); }

            // Exactly one Admin / Proprietor / Secretary.
            if (IsSingleton(role))
            {
                var existing = await _userManager.GetUsersInRoleAsync(role);
                if (existing.Any())
                {
                    TempData["Error"] = $"A {role} account already exists. There can only be one.";
                    await PrepareCreateViewAsync();
                    return View();
                }
            }

            // Students always get a generated password; staff set their own.
            var generated = role == Roles.Student || string.IsNullOrWhiteSpace(password);
            if (generated)
                password = role == Roles.Student
                    ? PasswordHelper.GenerateStudentPassword(fullName.Split(' ')[0])
                    : GenerateStaffPassword();

            var user = new ApplicationUser
            {
                FullName       = fullName.Trim(),
                UserName       = email.Trim(),
                Email          = email.Trim(),
                Role           = role,
                PhoneNumber    = phone,
                IsActive       = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, password!);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
                await PrepareCreateViewAsync();
                return View();
            }

            await _userManager.AddToRoleAsync(user, role);

            // Role-specific profile.
            if (role == Roles.Teacher)
            {
                var count = await _db.Teachers.CountAsync();
                _db.Teachers.Add(new Teacher
                {
                    UserId      = user.Id,
                    StaffNo     = $"DFES-STF-{(count + 1):D3}",
                    FirstName   = fullName.Split(' ')[0],
                    LastName    = fullName.Split(' ').Last(),
                    PhoneNumber = phone ?? "",
                    DateJoined  = DateTime.Today,
                    IsActive    = true
                });
                await _db.SaveChangesAsync();
            }
            else if (role == Roles.Student)
            {
                var count = await _db.Students.CountAsync();
                var student = new Student
                {
                    UserId      = user.Id,
                    AdmissionNo = $"DFES/{DateTime.Now.Year}/{(count + 1):D4}",
                    FirstName   = fullName.Split(' ')[0],
                    LastName    = fullName.Split(' ').Last(),
                    ClassName   = className ?? SchoolClasses.All[0],
                    Section     = "A",
                    IsActive    = true,
                    EnrolledAt  = DateTime.UtcNow
                };
                await _db.Students.AddAsync(student);
                await _db.SaveChangesAsync();

                // Give the new student the subjects their class offers.
                await SubjectCatalog.EnrolStudentAsync(_db, student.Id, student.ClassName);
            }

            TempData["Success"] = generated
                ? $"{role} account created for {fullName}. Password: {password} — share this once, then ask them to change it."
                : $"{role} account created for {fullName}.";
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
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string? newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var generated = string.IsNullOrWhiteSpace(newPassword);
            newPassword ??= GenerateStaffPassword();

            var token  = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Password reset for {user.Email}." + (generated ? $" New password: {newPassword}" : "")
                : string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        // ── Helpers ────────────────────────────────────────────────
        /// <summary>
        /// Works out which roles the signed-in user may create, and which singletons are taken.
        /// </summary>
        private async Task PrepareCreateViewAsync()
        {
            var existing = await _db.Users
                .Where(u => SingletonRoles.Contains(u.Role))
                .Select(u => u.Role)
                .ToListAsync();

            var allowed = new List<string>();

            // Singleton roles: offered only while the slot is empty.
            if (!existing.Contains(Roles.Admin))      allowed.Add(Roles.Admin);
            if (!existing.Contains(Roles.Proprietor)) allowed.Add(Roles.Proprietor);
            if (!existing.Contains(Roles.Secretary))  allowed.Add(Roles.Secretary);

            // Repeatable roles are always available to staff.
            allowed.AddRange(RepeatableRoles);

            ViewBag.AllowedRoles = allowed;
            ViewBag.ExistingSingletons = existing;
            ViewBag.Classes = SchoolClasses.All;
        }

        private static string GenerateStaffPassword()
        {
            const string letters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits  = "23456789";
            const string symbols = "!@#$%&*?";
            var random = Random.Shared;

            var chars = new List<char>
            {
                letters[random.Next(letters.Length)],
                "ABCDEFGHJKLMNPQRSTUVWXYZ"[random.Next(22)],
                digits[random.Next(digits.Length)],
                symbols[random.Next(symbols.Length)]
            };

            const string all = letters + digits + symbols;
            while (chars.Count < 12) chars.Add(all[random.Next(all.Length)]);
            return string.Concat(chars.OrderBy(_ => random.Next()));
        }
    }
}
