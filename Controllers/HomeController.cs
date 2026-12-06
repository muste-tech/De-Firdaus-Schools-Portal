using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;
        public HomeController(ApplicationDbContext db) => _db = db;

        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");
            return View();
        }

        public IActionResult Admissions() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitApplication(AdmissionApplication model, IFormFile? proofFile)
        {
            try
            {
                var count = await _db.AdmissionApplications.CountAsync();
                model.ApplicationNo = $"DFES-APP-{DateTime.Now.Year}-{(count + 1):D4}";
                model.AppliedAt     = DateTime.UtcNow;
                model.Status        = model.PaymentMethod == "BankTransfer" ? "Pending" : "Pending";

                if (proofFile != null && proofFile.Length > 0)
                {
                    var uploads = Path.Combine("wwwroot", "uploads", "proofs");
                    Directory.CreateDirectory(uploads);
                    var fileName = $"{model.ApplicationNo}_{Path.GetFileName(proofFile.FileName)}";
                    var filePath = Path.Combine(uploads, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await proofFile.CopyToAsync(stream);
                    model.ProofOfPayment = $"/uploads/proofs/{fileName}";
                }

                _db.AdmissionApplications.Add(model);
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Application submitted! Your Application No is: {model.ApplicationNo}. Keep this for reference.";
                return RedirectToAction("Admissions");
            }
            catch
            {
                TempData["Error"] = "Something went wrong. Please try again.";
                return RedirectToAction("Admissions");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitInterest(string fullName, string phone, string email, string classInterested, string message)
        {
            var interest = new AdmissionApplication
            {
                ApplicationNo = $"DFES-INT-{DateTime.Now.Year}-{DateTime.Now.Ticks}",
                FirstName     = fullName,
                ParentPhone   = phone,
                ParentEmail   = email,
                ClassApplying = classInterested,
                Remarks       = message,
                Type          = "Interest",
                Status        = "Pending",
                AppliedAt     = DateTime.UtcNow
            };
            _db.AdmissionApplications.Add(interest);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Thank you! We will contact you shortly.";
            return RedirectToAction("Admissions");
        }

        public IActionResult Error() => View();
    }
}
