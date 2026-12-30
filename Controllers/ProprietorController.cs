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
    /// Proprietor home for an attendance + report-card portal. Finance,
    /// admissions and login-audit screens have been removed — the proprietor now
    /// oversees students, teachers, attendance and countersigning report cards.
    /// </summary>
    // Admin may also open the report-card oversight pages (read-only review);
    // countersigning/reopening stay Proprietor-only via the per-action checks below.
    [Authorize(Roles = "Proprietor,Admin")]
    public class ProprietorController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProprietorController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalStudents   = await _db.Students.CountAsync(s => s.IsActive);
            ViewBag.TotalTeachers   = await _db.Teachers.CountAsync(t => t.IsActive);
            ViewBag.ReportCards     = await _db.ReportCards.CountAsync();
            // IsTeacherSigned / IsProprietorSigned are computed in code (they just check the
            // signature text is non-empty), so query on the stored signature columns instead —
            // EF cannot translate those computed members to SQL.
            ViewBag.PendingSign     = await _db.ReportCards.CountAsync(c =>
                c.TeacherSignature != null && c.TeacherSignature.Trim() != "" &&
                (c.ProprietorSignature == null || c.ProprietorSignature.Trim() == ""));
            ViewBag.TodayAttendance = await _db.Attendances.CountAsync(a => a.Date.Date == DateTime.Today);
            return View();
        }

        public async Task<IActionResult> Students()
            => View(await _db.Students.OrderBy(s => s.ClassName).ThenBy(s => s.LastName).ToListAsync());

        public async Task<IActionResult> Teachers()
            => View(await _db.Teachers.OrderBy(t => t.LastName).ToListAsync());

        public async Task<IActionResult> AttendanceReport(string? className, string? term, string? session, string? view)
        {
            var (records, groups, groupedView) = await AttendanceReportHelper.BuildAsync(_db, className, term, session, view);
            ViewBag.Classes         = SchoolClasses.All;
            ViewBag.Terms           = Terms.All;
            ViewBag.SelectedClass   = className;
            ViewBag.SelectedTerm    = term;
            ViewBag.SelectedSession = session;
            ViewBag.View            = groupedView;
            ViewBag.Groups          = groups;
            ViewBag.Sessions        = await _db.Attendances
                .Where(a => a.Session != "").Select(a => a.Session).Distinct().OrderByDescending(s => s).Take(10).ToListAsync();
            return View(records);
        }

        // ── Report cards ───────────────────────────────────────────

        /// <summary>
        /// Every class's report cards for a term, so the proprietor can review a sheet and
        /// countersign it. Only signed-and-countered cards can be published by the teacher.
        /// </summary>
        public async Task<IActionResult> ReportCards(string? className, string? term, string? session)
        {
            var selectedTerm    = Terms.All.Contains(term ?? "") ? term! : Terms.First;
            var selectedSession = string.IsNullOrWhiteSpace(session) ? CurrentSession() : session;
            var selectedClass   = SchoolClasses.All.Contains(className ?? "") ? className : null;

            var q = _db.ReportCards
                .Include(c => c.Student)
                .Where(c => c.Term == selectedTerm && c.Session == selectedSession);

            if (selectedClass != null) q = q.Where(c => c.ClassName == selectedClass);

            ViewBag.Classes  = SchoolClasses.All;
            ViewBag.ClassName = selectedClass;
            ViewBag.Term     = selectedTerm;
            ViewBag.Session  = selectedSession;
            ViewBag.Terms    = Terms.All;
            return View(await q.OrderBy(c => c.ClassName).ThenBy(c => c.Student!.LastName).ToListAsync());
        }

        /// <summary>
        /// The proprietor's own signature on a sheet, with his own remark. The typed
        /// remark wins; blank keeps whatever custom remark was stored, otherwise the
        /// automatic remark for the current average is stored. Signing twice is not possible.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SignReportCard(int id, string? className, string? term, string? session, string? proprietorRemark)
        {
            // Countersigning is the proprietor's attestation — Admin can review but not sign.
            if (!User.IsInRole(Roles.Proprietor)) return Forbid();

            var card = await _db.ReportCards.FirstOrDefaultAsync(c => c.Id == id);
            if (card == null) return NotFound();

            if (!card.IsTeacherSigned)
            {
                TempData["Error"] = "The class teacher must sign this sheet before the proprietor can countersign it.";
                return RedirectToAction(nameof(ReportCards), new { className, term, session });
            }

            if (card.IsProprietorSigned)
            {
                TempData["Info"] = "This sheet is already countersigned.";
                return RedirectToAction(nameof(ReportCards), new { className, term, session });
            }

            // Countersigning an empty sheet attests to nothing — block and say so.
            var hasScores = await _db.Results.AnyAsync(r =>
                r.StudentId == card.StudentId && r.Term == card.Term && r.Session == card.Session);
            if (!hasScores)
            {
                TempData["Error"] = "This sheet has no scores yet, so it cannot be countersigned.";
                return RedirectToAction(nameof(ReportCards), new { className, term, session });
            }

            var student = await _db.Students.FindAsync(card.StudentId);
            var average   = await TermAverageAsync(card.StudentId, card.Term, card.Session);

            card.ProprietorRemark = Grades.ResolveProprietorRemark(
                proprietorRemark, card.ProprietorRemark, average, preserveStored: false);

            var me = await _userManager.GetUserAsync(User);
            card.ProprietorSignature = string.IsNullOrWhiteSpace(me?.FullName) ? "Proprietor" : me!.FullName;
            card.ProprietorSignedAt  = DateTime.UtcNow;
            card.UpdatedAt           = DateTime.UtcNow;

            // Completing the pair again after a reopen closes the correction cycle:
            // the reopen record is cleared once the sheet is fully re-signed.
            if (card.IsTeacherSigned) { card.ReopenReason = null; card.ReopenedAt = null; card.ReopenedBy = null; }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Report card countersigned{(student == null ? "" : $" for {student.FirstName} {student.LastName}")}. The class teacher can publish it now.";
            return RedirectToAction(nameof(ReportCards), new { className, term, session });
        }

        /// <summary>
        /// Reopens a signed (and possibly published) sheet so a mistake can be corrected.
        /// Both signatures and the publication are removed — nothing can be published again
        /// until teacher and proprietor have both signed afresh. A reason is required and
        /// kept on the record, so unlocking a signed card is always explained.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> ReopenReportCard(int id, string? reason, string? className, string? term, string? session)
        {
            if (!User.IsInRole(Roles.Proprietor)) return Forbid();

            var card = await _db.ReportCards.Include(c => c.Student).FirstOrDefaultAsync(c => c.Id == id);
            if (card == null) return NotFound();

            if (!card.IsLocked)
            {
                TempData["Info"] = "This sheet is not signed or published, so it is already open for editing.";
                return RedirectToAction(nameof(ViewReportCard), new { id });
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please give a reason for reopening this signed sheet.";
                return RedirectToAction(nameof(ViewReportCard), new { id });
            }

            var studentName = card.Student != null ? $"{card.Student.FirstName} {card.Student.LastName}" : "this student";
            var me = await _userManager.GetUserAsync(User);

            card.TeacherSignature    = null;
            card.TeacherSignedAt     = null;
            card.ProprietorSignature = null;
            card.ProprietorSignedAt  = null;
            card.IsPublished         = false;
            card.ReopenReason         = reason.Trim();
            card.ReopenedAt           = DateTime.UtcNow;
            card.ReopenedBy           = me?.FullName ?? "Proprietor";
            card.UpdatedAt            = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Sheet for {studentName} reopened. The class teacher can now correct it — both signatures are needed again before publishing.";
            return RedirectToAction(nameof(ReportCards), new { className, term, session });
        }

        /// <summary>The printable sheet, exactly as the teacher and student see it.</summary>
        public async Task<IActionResult> ViewReportCard(int id)
        {
            // Reaching this page without a card id (an old bookmark, say) should send the
            // proprietor back to the list rather than show a bare "not found" page.
            if (id <= 0)
            {
                TempData["Info"] = "Choose a report card to view.";
                return RedirectToAction(nameof(ReportCards));
            }

            var card = await _db.ReportCards.Include(c => c.Student).FirstOrDefaultAsync(c => c.Id == id);
            if (card?.Student == null)
            {
                TempData["Error"] = "That report card no longer exists.";
                return RedirectToAction(nameof(ReportCards));
            }

            var view = await ReportCardAssembler.BuildAsync(_db, card.Student, card.Term, card.Session);
            return View("~/Views/Proprietor/ReviewReportCard.cshtml", view);
        }

        /// <summary>Term average over scored subjects, same basis as the printed card.</summary>
        private async Task<decimal> TermAverageAsync(int studentId, string term, string session)
        {
            var results = await _db.Results
                .Where(r => r.StudentId == studentId && r.Term == term && r.Session == session)
                .ToListAsync();
            return results.Count == 0 ? 0 : Math.Round(results.Sum(r => r.Total) / results.Count, 2);
        }

        private string CurrentSession()
        {
            var start = DateTime.Now.Month >= 9 ? DateTime.Now.Year : DateTime.Now.Year - 1;
            return $"{start}/{start + 1}";
        }
    }
}
