using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Secretary,Admin")]
    public class SecretaryController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public SecretaryController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents     = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.PendingAdmissions = await _db.AdmissionApplications.CountAsync(a => a.Status == "Pending");
            ViewBag.TotalPayments     = await _db.Payments.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.PendingPayments   = await _db.Payments.CountAsync(p => p.Status == "Pending");
            ViewBag.RecentApplications = await _db.AdmissionApplications.OrderByDescending(a => a.AppliedAt).Take(5).ToListAsync();
            return View();
        }

        // ── Students ───────────────────────────────────────────────
        public async Task<IActionResult> Students(string? search, string? className)
        {
            var q = _db.Students.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(s => s.FirstName.Contains(search) || s.LastName.Contains(search) || s.AdmissionNo.Contains(search));
            if (!string.IsNullOrWhiteSpace(className))
                q = q.Where(s => s.ClassName == className);
            ViewBag.Search    = search;
            ViewBag.ClassName = className;
            ViewBag.Classes   = SchoolClasses.All;
            return View(await q.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync());
        }

        public IActionResult CreateStudent() { ViewBag.Classes = SchoolClasses.All; return View(); }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStudent(Student model, IFormFile? photo)
        {
            ViewBag.Classes = SchoolClasses.All;
            try
            {
                // Validate required fields
                if (string.IsNullOrWhiteSpace(model.FirstName) || string.IsNullOrWhiteSpace(model.LastName) ||
                    string.IsNullOrWhiteSpace(model.ClassName) || string.IsNullOrWhiteSpace(model.ParentName))
                {
                    TempData["Error"] = "Please fill in all required fields (First Name, Last Name, Class, Parent Name)";
                    return View(model);
                }

                var count = await _db.Students.CountAsync();
                var admissionNo = $"DFES/{DateTime.Now.Year}/{(count+1):D4}";
                var defaultPassword = PasswordHelper.GenerateStudentPassword(model.FirstName);  // ✅ USE HELPER

                // ✅ STEP 1: CREATE USER FIRST (BEFORE STUDENT)
                var studentUser = new ApplicationUser
                {
                    UserName = admissionNo.ToLower(),
                    Email = $"{admissionNo.ToLower()}@defirdausschool.edu.ng",
                    FullName = $"{model.FirstName} {model.LastName}",
                    PhoneNumber = model.PhoneNumber ?? "",
                    Role = Roles.Student,
                    IsActive = true,
                    EmailConfirmed = true
                };

                var userResult = await _userManager.CreateAsync(studentUser, defaultPassword);
                if (!userResult.Succeeded)
                {
                    TempData["Error"] = "Failed to create login: " + string.Join(", ", userResult.Errors.Select(e => e.Description));
                    return View(model);
                }

                await _userManager.AddToRoleAsync(studentUser, Roles.Student);

                // ✅ STEP 2: NOW UPDATE STUDENT MODEL with valid UserId
                model.UserId = studentUser.Id;  // ✅ USE THE VALID ID FROM CREATED USER
                model.AdmissionNo = admissionNo;
                model.EnrolledAt = DateTime.UtcNow;
                model.IsActive = true;

                // Handle photo upload
                if (photo != null && photo.Length > 0)
                {
                    try
                    {
                        var dir = Path.Combine("wwwroot","uploads","students"); 
                        Directory.CreateDirectory(dir);
                        var fn  = $"{model.AdmissionNo.Replace("/","-")}_{Path.GetFileName(photo.FileName)}";
                        using var s = new FileStream(Path.Combine(dir, fn), FileMode.Create);
                        await photo.CopyToAsync(s);
                        model.PhotoPath = $"/uploads/students/{fn}";
                    }
                    catch { } // Continue even if photo upload fails
                }

                // ✅ STEP 3: ADD STUDENT TO DATABASE
                _db.Students.Add(model);
                await _db.SaveChangesAsync();

                // Give the new student the subjects their class offers.
                await SubjectCatalog.EnrolStudentAsync(_db, model.Id, model.ClassName);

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
                return RedirectToAction("Students");
            }
            catch (DbUpdateException ex)
            { 
                TempData["Error"] = "Database error: " + (ex.InnerException?.Message ?? ex.Message);
                return View(model); 
            }
            catch (Exception ex)
            { 
                TempData["Error"] = "Error: " + (ex.InnerException?.Message ?? ex.Message); 
                return View(model); 
            }
        }

        public async Task<IActionResult> StudentDetails(int id)
        {
            var s = await _db.Students.Include(x => x.Payments).Include(x => x.Attendances).FirstOrDefaultAsync(x => x.Id == id);
            return s == null ? NotFound() : View(s);
        }

        public async Task<IActionResult> EditStudent(int id)
        {
            var s = await _db.Students.FindAsync(id);
            if (s == null) return NotFound();
            ViewBag.Classes = SchoolClasses.All;
            return View(s);
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStudent(Student model)
        {
            ViewBag.Classes = SchoolClasses.All;
            var s = await _db.Students.FindAsync(model.Id);
            if (s == null) return NotFound();
            s.FirstName = model.FirstName; s.LastName = model.LastName; s.MiddleName = model.MiddleName;
            s.Gender = model.Gender; s.DateOfBirth = model.DateOfBirth; s.Address = model.Address;
            s.PhoneNumber = model.PhoneNumber; s.ParentName = model.ParentName; s.ParentPhone = model.ParentPhone;
            s.ClassName = model.ClassName; s.Section = model.Section; s.Session = model.Session; s.Religion = model.Religion;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Student updated.";
            return RedirectToAction("Students");
        }

        // ── Payments ───────────────────────────────────────────────
        public async Task<IActionResult> Payments(string? status, string? term)
        {
            var q = _db.Payments.Include(p => p.Student).AsQueryable();
            if (!string.IsNullOrWhiteSpace(status)) q = q.Where(p => p.Status == status);
            if (!string.IsNullOrWhiteSpace(term))   q = q.Where(p => p.Term == term);
            ViewBag.Terms = Terms.All;
            return View(await q.OrderByDescending(p => p.PaidOn).ToListAsync());
        }

        public async Task<IActionResult> RecordPayment()
        {
            ViewBag.Students = await _db.Students.Where(s => s.IsActive).OrderBy(s => s.LastName).ToListAsync();
            ViewBag.Terms    = Terms.All;
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int studentId, string paymentType, decimal totalAmount, decimal amountPaid, string paymentMethod, string term, string session, bool isInstalment, string? remarks, string? transactionRef, IFormFile? proofFile)
        {
            try
            {
                var user  = await _userManager.GetUserAsync(User);
                var count = await _db.Payments.CountAsync();
                var receipt = $"RCPT-{DateTime.Now.Year}-{(count+1):D5}";
                var balance = totalAmount - amountPaid;

                string? proofPath = null;
                if (proofFile != null && proofFile.Length > 0)
                {
                    var dir = Path.Combine("wwwroot","uploads","proofs"); Directory.CreateDirectory(dir);
                    var fn  = $"{receipt}_{Path.GetFileName(proofFile.FileName)}";
                    using var s = new FileStream(Path.Combine(dir, fn), FileMode.Create);
                    await proofFile.CopyToAsync(s);
                    proofPath = $"/uploads/proofs/{fn}";
                }

                var payment = new Payment
                {
                    StudentId = studentId, PaymentType = paymentType, TotalAmount = totalAmount,
                    AmountPaid = amountPaid, Balance = balance, IsInstalment = isInstalment,
                    PaymentMethod = paymentMethod, ReceiptNo = receipt, Term = term, Session = session,
                    Status = balance <= 0 ? "Paid" : "Partial", RecordedBy = user?.FullName ?? "",
                    Remarks = remarks ?? "", TransactionRef = transactionRef, ProofOfPayment = proofPath
                };
                _db.Payments.Add(payment);
                await _db.SaveChangesAsync();

                if (isInstalment && amountPaid > 0)
                {
                    _db.Instalments.Add(new InstalmentPayment { PaymentId = payment.Id, Amount = amountPaid, Method = paymentMethod, RecordedBy = user?.FullName ?? "", TransactionRef = transactionRef });
                    await _db.SaveChangesAsync();
                }

                TempData["Success"] = $"Payment recorded. Receipt: {receipt}";
                return RedirectToAction("Payments");
            }
            catch (Exception ex)
            { TempData["Error"] = "Error: " + ex.Message; return RedirectToAction("RecordPayment"); }
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInstalment(int paymentId, decimal amount, string method, string? transRef)
        {
            var payment = await _db.Payments.FindAsync(paymentId);
            if (payment == null) return NotFound();
            var user = await _userManager.GetUserAsync(User);
            payment.AmountPaid += amount;
            payment.Balance    -= amount;
            payment.Status      = payment.Balance <= 0 ? "Paid" : "Partial";
            _db.Instalments.Add(new InstalmentPayment { PaymentId = paymentId, Amount = amount, Method = method, RecordedBy = user?.FullName ?? "", TransactionRef = transRef });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Instalment recorded.";
            return RedirectToAction("Payments");
        }

        public async Task<IActionResult> Receipt(int id)
        {
            var p = await _db.Payments.Include(x => x.Student).Include(x => x.Instalments).FirstOrDefaultAsync(x => x.Id == id);
            return p == null ? NotFound() : View(p);
        }

        // ── Salary ─────────────────────────────────────────────────
        public async Task<IActionResult> Salary()
            => View(await _db.Salaries.Include(s => s.Teacher).OrderByDescending(s => s.CreatedAt).ToListAsync());

        public async Task<IActionResult> RecordSalary()
        {
            ViewBag.Teachers = await _db.Teachers.Where(t => t.IsActive).ToListAsync();
            return View();
        }

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordSalary(int teacherId, decimal basicSalary, decimal allowances, decimal deductions, string month, string paymentStatus, string? remarks)
        {
            var user = await _userManager.GetUserAsync(User);
            var net  = basicSalary + allowances - deductions;
            _db.Salaries.Add(new Salary { TeacherId = teacherId, BasicSalary = basicSalary, Allowances = allowances, Deductions = deductions, NetSalary = net, Month = month, PaymentStatus = paymentStatus, PaidOn = paymentStatus == "Paid" ? DateTime.UtcNow : null, Remarks = remarks ?? "", RecordedBy = user?.FullName ?? "" });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Salary recorded.";
            return RedirectToAction("Salary");
        }

        // ── Expenses ───────────────────────────────────────────────
        public async Task<IActionResult> Expenses()
            => View(await _db.Expenses.OrderByDescending(e => e.ExpenseDate).ToListAsync());

        public IActionResult RecordExpense() => View();

        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordExpense(string title, string category, decimal amount, DateTime expenseDate, string paidTo, string approvedBy, string? remarks)
        {
            var user = await _userManager.GetUserAsync(User);
            _db.Expenses.Add(new Expense { Title = title, Category = category, Amount = amount, ExpenseDate = expenseDate, PaidTo = paidTo, ApprovedBy = approvedBy, Remarks = remarks ?? "", RecordedBy = user?.FullName ?? "" });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Expense recorded.";
            return RedirectToAction("Expenses");
        }

        // ── Admissions ─────────────────────────────────────────────
        public async Task<IActionResult> Admissions()
            => View(await _db.AdmissionApplications.OrderByDescending(a => a.AppliedAt).ToListAsync());

        // ── Notices ────────────────────────────────────────────────
        public async Task<IActionResult> Notices()
            => View(await _db.Notices.OrderByDescending(n => n.CreatedAt).ToListAsync());

        // ── Financial Report ───────────────────────────────────────
        public async Task<IActionResult> FinancialReport(string? term, string? session)
        {
            var paymentsQ = _db.Payments.AsQueryable();
            var expensesQ = _db.Expenses.AsQueryable();
            if (!string.IsNullOrWhiteSpace(term))    paymentsQ = paymentsQ.Where(p => p.Term == term);
            if (!string.IsNullOrWhiteSpace(session))  paymentsQ = paymentsQ.Where(p => p.Session == session);
            ViewBag.TotalIncome   = await paymentsQ.SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.TotalExpenses = await expensesQ.SumAsync(e => (decimal?)e.Amount) ?? 0;
            ViewBag.TotalSalaries = await _db.Salaries.Where(s => s.PaymentStatus == "Paid").SumAsync(s => (decimal?)s.NetSalary) ?? 0;
            ViewBag.Terms         = Terms.All;
            return View();
        }

        // ── Attendance Report ──────────────────────────────────────
        public async Task<IActionResult> AttendanceReport(string? className, string? term)
        {
            var q = _db.Attendances.Include(a => a.Student).AsQueryable();
            if (!string.IsNullOrWhiteSpace(className)) q = q.Where(a => a.ClassName == className);
            if (!string.IsNullOrWhiteSpace(term))      q = q.Where(a => a.Term == term);
            ViewBag.Classes        = SchoolClasses.All;
            ViewBag.Terms          = Terms.All;
            ViewBag.SelectedClass  = className;
            ViewBag.SelectedTerm   = term;
            return View(await q.OrderByDescending(a => a.Date).Take(500).ToListAsync());
        }
    }
}
