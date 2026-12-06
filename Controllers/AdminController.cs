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
        public async Task<IActionResult> Users()
            => View(await _userManager.Users.OrderBy(u => u.FullName).ToListAsync());

        public IActionResult CreateUser() => View();

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(string fullName, string email, string role, string password, string? phone)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            { TempData["Error"] = "All fields are required."; return View(); }

            // Enforce single Proprietor account
            if (role == Roles.Proprietor)
            {
                var existing = await _userManager.GetUsersInRoleAsync(Roles.Proprietor);
                if (existing.Any()) { TempData["Error"] = "A Proprietor account already exists."; return View(); }
            }

            var user = new ApplicationUser { FullName = fullName, UserName = email, Email = email, Role = role, PhoneNumber = phone, IsActive = true, EmailConfirmed = true };
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            { TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description)); return View(); }

            await _userManager.AddToRoleAsync(user, role);

            // Create teacher profile
            if (role == Roles.Teacher)
            {
                var count = await _db.Teachers.CountAsync();
                _db.Teachers.Add(new Teacher { UserId = user.Id, StaffNo = $"DFES-STF-{(count+1):D3}", FirstName = fullName.Split(' ')[0], LastName = fullName.Split(' ').Last(), DateJoined = DateTime.Today });
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = $"Account created for {fullName}.";
            return RedirectToAction("Users");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = $"User {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction("Users");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            var token  = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Password reset." : string.Join(", ", result.Errors.Select(e => e.Description));
            return RedirectToAction("Users");
        }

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

        // ── CBT Exams ──────────────────────────────────────────────
        public async Task<IActionResult> ExamSessions()
            => View(await _db.CbtExamSessions.OrderByDescending(e => e.StartTime).ToListAsync());

        public async Task<IActionResult> PendingQuestions()
            => View(await _db.CbtQuestions.Where(q => !q.IsApproved)
                                         .OrderByDescending(q => q.CreatedAt)
                                         .ToListAsync());

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExamSession(string subject, string className, DateTime startTime, int durationMins)
        {
            var user = await _userManager.GetUserAsync(User);
            _db.CbtExamSessions.Add(new CbtExamSession
            {
                Subject      = subject,
                ClassName    = className,
                StartTime    = startTime,
                EndTime      = startTime.AddMinutes(durationMins),
                DurationMins = durationMins,
                Term         = Terms.First,
                Session      = DateTime.Now.Year + "/" + (DateTime.Now.Year + 1),
                IsActive     = true,
                CreatedBy    = user?.FullName ?? ""
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Exam session created for {subject} ({className}).";
            return RedirectToAction("ExamSessions");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRevision(int id)
        {
            var exam = await _db.CbtExamSessions.FindAsync(id);
            if (exam == null) return NotFound();

            exam.IsRevisionPeriod = !exam.IsRevisionPeriod;
            // Revision period opens the question bank to students; keep the exam itself closed.
            exam.IsActive = !exam.IsRevisionPeriod;
            await _db.SaveChangesAsync();

            TempData["Success"] = exam.IsRevisionPeriod
                ? "Revision period started — students can now review past questions."
                : "Revision period ended.";
            return RedirectToAction("ExamSessions");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveQuestion(int id)
        {
            var q = await _db.CbtQuestions.FindAsync(id);
            if (q == null) return NotFound();
            q.IsApproved = true;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Question approved.";
            return RedirectToAction("PendingQuestions");
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectQuestion(int id)
        {
            var q = await _db.CbtQuestions.FindAsync(id);
            if (q == null) return NotFound();
            _db.CbtQuestions.Remove(q);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Question rejected and removed.";
            return RedirectToAction("PendingQuestions");
        }

        // ── Settings ───────────────────────────────────────────────
        public IActionResult Settings() => View();
    }
}
