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
    /// The single student create/edit flow, shared by Admin, Proprietor and Secretary.
    ///
    /// Before this controller there were three copies of the same form and handler
    /// (Admin/EnrollStudent, Secretary/CreateStudent, and a bare-bones Student branch
    /// inside Users/Create). They had drifted: the office forms offered classes that
    /// don't exist ("Nursery 1", "Primary 1"…) while the real class list is Basic 1-6 /
    /// JSS / SS, one form let you upload a photo and the other didn't, and so on.
    /// Everything now goes through <see cref="Form"/> / <see cref="Save"/> here, and the
    /// old routes redirect here so old bookmarks and links keep working.
    /// </summary>
    [Authorize(Roles = "Admin,Proprietor,Secretary")]
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public StudentsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _db = db; _userManager = userManager; _env = env;
        }

        // ── The one form (create: no id, edit: with id) ────────────────
        public async Task<IActionResult> Form(int? id)
        {
            var model = new StudentFormModel();
            string? existingPhoto = null;
            string? admissionNo = null;

            if (id is > 0)
            {
                var existing = await _db.Students.FindAsync(id.Value);
                if (existing == null) return NotFound();
                model = StudentFormModel.FromStudent(existing);
                existingPhoto = existing.PhotoPath;
                admissionNo = existing.AdmissionNo;
            }

            PrepareFormView(model, existingPhoto, admissionNo);
            return View(model);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(StudentFormModel model, IFormFile? photo)
        {
            // Never trust a forged class name — it must be a real school class.
            model.ClassName = (model.ClassName ?? "").Trim();
            var isEdit = model.IsEdit;

            if (!Validate(model, isEdit))
            {
                // Re-show the form with everything the user typed still in it
                // (the old forms lost the whole entry on any error).
                Student? existing = null;
                if (isEdit) existing = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == model.Id);
                PrepareFormView(model, existing?.PhotoPath, existing?.AdmissionNo);
                return View("Form", model);
            }

            return isEdit
                ? await SaveEditAsync(model, photo)
                : await SaveCreateAsync(model, photo);
        }

        // ── Create ──────────────────────────────────────────────────────
        private async Task<IActionResult> SaveCreateAsync(StudentFormModel model, IFormFile? photo)
        {
            // One admission number, used as the login username when no email is given.
            var admissionNo = await NextAdmissionNoAsync();

            var email = string.IsNullOrWhiteSpace(model.Email)
                ? $"{Slug(admissionNo)}@defirdausschool.edu.ng"
                : model.Email.Trim().ToLowerInvariant();

            if (await _userManager.FindByEmailAsync(email) != null)
            {
                TempData["Error"] = $"“{email}” is already used by another account. Use a different email, or leave the email blank to use the admission number.";
                PrepareFormView(model);
                return View("Form", model);
            }

            // The office chooses a password the student can actually remember.
            // Blank = the memorable generated one (still shown once, still must-change),
            // never silently invent a long random string nobody can type.
            var supplied = !string.IsNullOrWhiteSpace(model.Password);
            var password = supplied ? model.Password! : PasswordHelper.GenerateMemorablePassword();

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = FullName(model).Trim(),
                PhoneNumber = model.PhoneNumber ?? "",
                Role = Roles.Student,
                IsActive = true,
                EmailConfirmed = true,
                // A password the office set on the student's behalf is temporary:
                // the student still picks their own at first sign-in, but the office
                // password itself is human-chosen, not a 12-char random string.
                MustChangePassword = true
            };

            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
                PrepareFormView(model);
                return View("Form", model);
            }
            await _userManager.AddToRoleAsync(user, Roles.Student);

            var student = new Student
            {
                UserId = user.Id,
                AdmissionNo = admissionNo,
                FirstName = model.FirstName.Trim(),
                MiddleName = (model.MiddleName ?? "").Trim(),
                LastName = model.LastName.Trim(),
                Gender = model.Gender ?? "",
                DateOfBirth = model.DateOfBirth,
                ClassName = model.ClassName,
                Section = string.IsNullOrWhiteSpace(model.Section) ? "A" : model.Section.Trim(),
                Arm = SchoolClasses.NormaliseArm(model.ClassName, model.Arm),
                Session = (model.Session ?? "").Trim(),
                PhoneNumber = (model.PhoneNumber ?? "").Trim(),
                Religion = (model.Religion ?? "").Trim(),
                Address = (model.Address ?? "").Trim(),
                ParentName = model.ParentName.Trim(),
                ParentPhone = (model.ParentPhone ?? "").Trim(),
                EnrolledAt = DateTime.UtcNow,
                IsActive = true
            };

            var (photoError, storedPhoto) = await SavePhotoAsync(photo);
            if (photoError != null)
            {
                // Roll the login back so a bad photo doesn't leave an orphan account.
                await _userManager.DeleteAsync(user);
                TempData["Error"] = photoError;
                PrepareFormView(model);
                return View("Form", model);
            }
            if (storedPhoto != null) student.PhotoPath = $"/uploads/students/{storedPhoto}";

            _db.Students.Add(student);
            await _db.SaveChangesAsync();

            // The student offers their class's subjects (for SS: core + their arm).
            await SubjectCatalog.EnrolStudentAsync(_db, student.Id, student.ClassName, student.Arm);

            _db.LoginAudits.Add(new LoginAudit
            {
                UserId = user.Id, FullName = user.FullName, Action = "Enrolled", Role = Roles.Student,
                Timestamp = DateTime.UtcNow, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = supplied
                ? $"Student enrolled ✓  Admission No: {admissionNo} · Login: {email} · Password: the one you set (ask the student to change it after first sign-in)."
                : $"Student enrolled ✓  Admission No: {admissionNo} · Login: {email} · Temporary password: {password} (shown once — write it down, the student must change it at first sign-in).";
            return RedirectToAction("Students", "Secretary");
        }

        // ── Edit ────────────────────────────────────────────────────────
        private async Task<IActionResult> SaveEditAsync(StudentFormModel model, IFormFile? photo)
        {
            var student = await _db.Students.FindAsync(model.Id);
            if (student == null) return NotFound();

            var previousClass = student.ClassName;
            var previousArm   = student.Arm;

            // Note: the tracked entity is mutated below, but it is NOT flushed to the
            // database until after the photo check — a rejected photo leaves the
            // stored record untouched (the form is re-shown with the typed values).

            student.FirstName = model.FirstName.Trim();
            student.MiddleName = (model.MiddleName ?? "").Trim();
            student.LastName = model.LastName.Trim();
            student.Gender = model.Gender ?? "";
            student.DateOfBirth = model.DateOfBirth;
            student.ClassName = model.ClassName;
            student.Section = string.IsNullOrWhiteSpace(model.Section) ? "A" : model.Section.Trim();
            student.Arm = SchoolClasses.NormaliseArm(model.ClassName, model.Arm);
            student.Session = (model.Session ?? "").Trim();
            student.PhoneNumber = (model.PhoneNumber ?? "").Trim();
            student.Religion = (model.Religion ?? "").Trim();
            student.Address = (model.Address ?? "").Trim();
            student.ParentName = model.ParentName.Trim();
            student.ParentPhone = (model.ParentPhone ?? "").Trim();

            // Validate the photo BEFORE writing anything: if it is rejected, NOTHING
            // is saved — no half-applied class change with the old class's subjects
            // left behind, and no login name/phone update either.
            var (photoError, storedPhoto) = await SavePhotoAsync(photo);
            if (photoError != null)
            {
                TempData["Error"] = photoError;
                PrepareFormView(model, student.PhotoPath, student.AdmissionNo);
                return View("Form", model);
            }
            if (storedPhoto != null) student.PhotoPath = $"/uploads/students/{storedPhoto}";

            // Keep the linked login in step with the profile, so the student isn't
            // shown under a different name in the Users list from their class list.
            var user = await _userManager.FindByIdAsync(student.UserId);
            if (user != null)
            {
                user.FullName = FullName(model).Trim();

                // Login email: apply a changed email properly (Email, UserName and
                // Normalized* via SetEmailAsync, which also re-stamps the security
                // token so the old login stops working). Blank in the form = keep.
                var wantedEmail = (model.Email ?? "").Trim().ToLowerInvariant();
                if (!string.IsNullOrWhiteSpace(wantedEmail) &&
                    !string.Equals(wantedEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                {
                    var clash = await _userManager.FindByEmailAsync(wantedEmail);
                    if (clash != null && clash.Id != user.Id)
                    {
                        TempData["Error"] = $"“{wantedEmail}” is already used by another account — the email was left unchanged.";
                    }
                    else
                    {
                        var setResult = await _userManager.SetEmailAsync(user, wantedEmail);
                        if (setResult.Succeeded)
                        {
                            user.UserName = wantedEmail;
                            await _userManager.UpdateAsync(user);
                        }
                        else
                        {
                            TempData["Error"] = "Student saved, but the login email was not changed: " +
                                                string.Join(", ", setResult.Errors.Select(e => e.Description));
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(model.PhoneNumber)) user.PhoneNumber = model.PhoneNumber.Trim();
                await _userManager.UpdateAsync(user);
            }

            await _db.SaveChangesAsync();

            // Class or arm changed: move the student onto the new offers WITHOUT
            // deleting their old subject rows. The old code removed every StudentSubject
            // row, which orphaned (or cascaded away) all past scores. Scores are keyed
            // by subject name, so hiding the old offers keeps history intact.
            if (!string.Equals(previousClass, student.ClassName, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(previousArm, student.Arm, StringComparison.OrdinalIgnoreCase))
            {
                var newSubjectIds = await _db.Subjects
                    .Where(s => s.ClassName == student.ClassName && s.IsActive)
                    .Select(s => s.Id).ToListAsync();

                var wantedNames = SubjectCatalog.DefaultOfferedFor(student.ClassName, student.Arm);

                var myOffers = await _db.StudentSubjects.Where(ss => ss.StudentId == student.Id).ToListAsync();
                var subjectNames = await _db.Subjects.AsNoTracking()
                    .Where(s => newSubjectIds.Contains(s.Id))
                    .Select(s => new { s.Id, s.Name }).ToListAsync();
                var nameById = subjectNames.ToDictionary(s => s.Id, s => s.Name);

                foreach (var offer in myOffers)
                {
                    // Subjects in the new class/arm come on; everything else (old class,
                    // or the other arms' subjects) goes off — rows kept, scores intact.
                    offer.IsActive = nameById.TryGetValue(offer.SubjectId, out var nm) &&
                                     wantedNames.Contains(nm, StringComparer.OrdinalIgnoreCase);
                }
                await _db.SaveChangesAsync();

                await SubjectCatalog.EnrolStudentAsync(_db, student.Id, student.ClassName, student.Arm);
            }

            // Optional password change from the office side of the edit form.
            if (!string.IsNullOrWhiteSpace(model.Password) && user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var reset = await _userManager.ResetPasswordAsync(user, token, model.Password);
                if (!reset.Succeeded)
                {
                    TempData["Error"] = "Student saved, but the password was not changed: " +
                                        string.Join(", ", reset.Errors.Select(e => e.Description));
                    return RedirectToAction("Form", new { id = student.Id });
                }
                user.MustChangePassword = true;
                await _userManager.UpdateAsync(user);
            }

            TempData["Success"] = "Student updated.";
            return RedirectToAction("Students", "Secretary");
        }

        // ── Validation ──────────────────────────────────────────────────
        private bool Validate(StudentFormModel m, bool isEdit)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(m.FirstName)) errors.Add("First name is required.");
            if (string.IsNullOrWhiteSpace(m.LastName)) errors.Add("Last name is required.");
            if (string.IsNullOrWhiteSpace(m.ParentName)) errors.Add("Parent/guardian name is required.");
            if (string.IsNullOrWhiteSpace(m.ParentPhone)) errors.Add("Parent/guardian phone is required.");
            if (!SchoolClasses.All.Contains(m.ClassName))
                errors.Add($"“{m.ClassName}” is not a class in this school. Choose one from the list.");
            if (m.DateOfBirth == default || m.DateOfBirth > DateTime.Today)
                errors.Add("Date of birth must be a date in the past.");
            if (!string.IsNullOrWhiteSpace(m.Email) && !m.Email.Contains('@'))
                errors.Add("That email doesn't look right — or leave it blank and the admission number will be used.");

            var pw = m.Password ?? "";
            if (!isEdit && !string.IsNullOrWhiteSpace(pw) && pw.Length < 8)
                errors.Add("Password is too short — use at least 8 characters the student can remember (e.g. a word + numbers).");
            if (!string.IsNullOrWhiteSpace(pw))
            {
                if (pw.Length < PasswordHelper.MinLength)
                    errors.Add($"Password must be at least {PasswordHelper.MinLength} characters.");
                if (!string.Equals(pw, m.ConfirmPassword ?? "", StringComparison.Ordinal))
                    errors.Add("The password and its confirmation don't match.");
            }

            if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
            return errors.Count == 0;
        }

        private void PrepareFormView(StudentFormModel model, string? existingPhoto = null, string? admissionNo = null)
        {
            ViewBag.Classes = SchoolClasses.All;
            ViewBag.Arms = SchoolClasses.Arms;
            ViewBag.Model = model;
            ViewBag.IsEdit = model.IsEdit;
            ViewBag.ExistingPhoto = existingPhoto;
            ViewBag.AdmissionNo = admissionNo;
        }

        private async Task<(string? Error, string? Stored)> SavePhotoAsync(IFormFile? photo)
        {
            if (photo == null || photo.Length == 0) return (null, null);
            var dir = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "students");
            return await FileUploadHelper.SaveImageAsync(photo, dir);
        }

        private async Task<string> NextAdmissionNoAsync()
        {
            var count = await _db.Students.CountAsync();
            var candidate = $"DFES/{DateTime.Now.Year}/{(count + 1):D4}";
            // Count-based numbers can collide after a deletion; nudge forward until free.
            while (await _db.Students.AnyAsync(s => s.AdmissionNo == candidate))
            {
                count++;
                candidate = $"DFES/{DateTime.Now.Year}/{(count + 1):D4}";
            }
            return candidate;
        }

        private static string FullName(StudentFormModel m) =>
            string.Join(" ", new[] { m.FirstName, m.MiddleName, m.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));

        private static string Slug(string admissionNo) =>
            admissionNo.ToLowerInvariant().Replace("/", "-");
    }
}
