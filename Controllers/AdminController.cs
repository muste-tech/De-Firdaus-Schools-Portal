using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents  = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.TotalTeachers  = await _db.Teachers.CountAsync(t => t.IsActive);
            ViewBag.TotalPayments  = await _db.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.TotalExpenses  = await _db.Expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
            ViewBag.PendingAdmissions = await _db.AdmissionApplications.CountAsync(a => a.Status == "Pending");
            ViewBag.RecentLogins   = await _db.LoginAudits.OrderByDescending(l => l.Timestamp).Take(8).ToListAsync();
            ViewBag.ActiveNotices  = await _db.Notices.Where(n => n.IsActive).CountAsync();
            return View();
        }

        // ── Users ──────────────────────────────────────────────────
        // Account management lives in UsersController, shared by Admin, Proprietor and Secretary.
        public IActionResult Users() => RedirectToAction("Index", "Users");

        // ── Notices ────────────────────────────────────────────────
        public async Task<IActionResult> Notices()
            => View(await _db.Notices.OrderByDescending(n => n.CreatedAt).ToListAsync());

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNotice(string title, string content, string target, DateTime? expiresAt)
        {
            var user = await _userManager.GetUserAsync(User);
            _db.Notices.Add(new Notice { Title = title, Content = content, Target = target, ExpiresAt = expiresAt, CreatedBy = user?.FullName ?? "", IsActive = true });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Notice posted.";
            return RedirectToAction("Notices");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotice(int id)
        {
            var n = await _db.Notices.FindAsync(id);
            if (n != null) { _db.Notices.Remove(n); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Notice deleted.";
            return RedirectToAction("Notices");
        }

        // ── Admissions ─────────────────────────────────────────────
        public async Task<IActionResult> Admissions()
            => View(await _db.AdmissionApplications.OrderByDescending(a => a.AppliedAt).ToListAsync());

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewAdmission(int id, string status, string remarks)
        {
            var app = await _db.AdmissionApplications.FindAsync(id);
            if (app == null) return NotFound();
            var user = await _userManager.GetUserAsync(User);
            app.Status     = status;
            app.Remarks    = remarks;
            app.ReviewedAt = DateTime.UtcNow;
            app.ReviewedBy = user?.FullName ?? "";
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Application {status}.";
            return RedirectToAction("Admissions");
        }

        // ── Student Enrollment ─────────────────────────────────────
        public IActionResult EnrollStudent()
        {
            ViewBag.Classes = SchoolClasses.All;
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> EnrollStudent(string firstName, string lastName, string middleName, string gender, DateTime dateOfBirth, string className, string phone, string religion, string parentName, string parentPhone)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || 
                    string.IsNullOrWhiteSpace(className) || string.IsNullOrWhiteSpace(parentName))
                {
                    TempData["Error"] = "Required fields: First Name, Last Name, Class, Parent Name";
                    ViewBag.Classes = SchoolClasses.All;
                    return View();
                }

                var count = await _db.Students.CountAsync();
                var admissionNo = $"DFES/{DateTime.Now.Year}/{(count+1):D4}";
                var defaultPassword = PasswordHelper.GenerateStudentPassword(firstName);  // ✅ USE HELPER

                // ✅ STEP 1: CREATE USER FIRST (BEFORE STUDENT)
                var studentUser = new ApplicationUser
                {
                    UserName = admissionNo.ToLower(),
                    Email = $"{admissionNo.ToLower()}@defirdausschool.edu.ng",
                    FullName = $"{firstName} {lastName}",
                    PhoneNumber = phone ?? "",
                    Role = "Student",
                    IsActive = true,
                    EmailConfirmed = true
                };

                var userResult = await _userManager.CreateAsync(studentUser, defaultPassword);
                if (!userResult.Succeeded)
                {
                    TempData["Error"] = "Failed to create login: " + string.Join(", ", userResult.Errors.Select(e => e.Description));
                    ViewBag.Classes = SchoolClasses.All;
                    return View();
                }

                await _userManager.AddToRoleAsync(studentUser, "Student");

                // ✅ STEP 2: NOW CREATE STUDENT with the valid UserId from created user
                var student = new Student
                {
                    UserId = studentUser.Id,  // ✅ USE THE VALID ID FROM CREATED USER
                    FirstName = firstName,
                    LastName = lastName,
                    MiddleName = middleName ?? "",
                    Gender = gender ?? "",
                    DateOfBirth = dateOfBirth,
                    ClassName = className,
                    PhoneNumber = phone ?? "",
                    Religion = religion ?? "",
                    ParentName = parentName,
                    ParentPhone = parentPhone ?? "",
                    AdmissionNo = admissionNo,
                    EnrolledAt = DateTime.UtcNow,
                    IsActive = true
                };

                _db.Students.Add(student);
                await _db.SaveChangesAsync();

                // Give the new student the subjects their class offers.
                await SubjectCatalog.EnrolStudentAsync(_db, student.Id, student.ClassName);

                // Log enrollment
                _db.LoginAudits.Add(new LoginAudit
                {
                    UserId = studentUser.Id,
                    FullName = studentUser.FullName,
                    Action = "Enrolled",
                    Role = "Student",
                    Timestamp = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""
                });
                await _db.SaveChangesAsync();

                TempData["Success"] = $"✓ Student enrolled!\n\nAdmission No: {admissionNo}\nLogin Email: {studentUser.Email}\nDefault Password: {defaultPassword}\n\nShare credentials with student.";
                return RedirectToAction("StudentsList");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.InnerException?.Message ?? ex.Message}";
                ViewBag.Classes = SchoolClasses.All;
                return View();
            }
        }

        public async Task<IActionResult> StudentsList()
        {
            var students = await _db.Students.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync();
            return View(students);
        }

        // ── Audit ──────────────────────────────────────────────────
        public async Task<IActionResult> LoginAudit()
            => View(await _db.LoginAudits.OrderByDescending(l => l.Timestamp).Take(300).ToListAsync());

        public async Task<IActionResult> NavigationAudit()
            => View(await _db.NavigationAudits.OrderByDescending(n => n.Timestamp).Take(300).ToListAsync());

        // ── Class Assignments ──────────────────────────────────────
        public async Task<IActionResult> ClassAssignments()
        {
            ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.LastName).ToListAsync();
            ViewBag.Classes  = SchoolClasses.All;
            return View(await _db.TeacherClasses
                .Include(c => c.Teacher)
                .OrderBy(c => c.ClassName).ThenBy(c => c.Teacher!.LastName)
                .ToListAsync());
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTeacher(int teacherId, string className)
        {
            if (string.IsNullOrWhiteSpace(className) || !SchoolClasses.All.Contains(className))
            { TempData["Error"] = "Choose a valid class."; return RedirectToAction("ClassAssignments"); }

            var teacher = await _db.Teachers.FindAsync(teacherId);
            if (teacher == null) { TempData["Error"] = "Teacher not found."; return RedirectToAction("ClassAssignments"); }

            if (await _db.TeacherClasses.AnyAsync(c => c.TeacherId == teacherId && c.ClassName == className))
            { TempData["Info"] = $"{teacher.FirstName} is already assigned to {className}."; return RedirectToAction("ClassAssignments"); }

            _db.TeacherClasses.Add(new TeacherClass { TeacherId = teacherId, ClassName = className });
            // First assignment also becomes the teacher's form class.
            teacher.AssignedClass ??= className;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{teacher.FirstName} {teacher.LastName} assigned to {className}.";
            return RedirectToAction("ClassAssignments");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> UnassignTeacher(int id)
        {
            var link = await _db.TeacherClasses.Include(c => c.Teacher).FirstOrDefaultAsync(c => c.Id == id);
            if (link == null) return NotFound();

            _db.TeacherClasses.Remove(link);
            if (link.Teacher != null && link.Teacher.AssignedClass == link.ClassName)
                link.Teacher.AssignedClass = await _db.TeacherClasses
                    .Where(c => c.TeacherId == link.TeacherId && c.Id != id)
                    .Select(c => c.ClassName).FirstOrDefaultAsync();

            await _db.SaveChangesAsync();
            TempData["Success"] = "Assignment removed.";
            return RedirectToAction("ClassAssignments");
        }

        // ── Settings ───────────────────────────────────────────────
        public IActionResult Settings() => View();
    }
}
