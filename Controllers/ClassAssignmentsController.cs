using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    /// <summary>
    /// Teacher-to-class assignments. This used to live inside the Admin-only controller, which
    /// meant the Secretary and Proprietor saw the menu link but were refused the page. The
    /// school office works as a team, so all three roles share it here.
    /// </summary>
    [Authorize(Roles = "Admin,Proprietor,Secretary")]
    public class ClassAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ClassAssignmentsController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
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
            { TempData["Error"] = "Choose a valid class."; return RedirectToAction(nameof(Index)); }

            var teacher = await _db.Teachers.FindAsync(teacherId);
            if (teacher == null) { TempData["Error"] = "Teacher not found."; return RedirectToAction(nameof(Index)); }

            if (await _db.TeacherClasses.AnyAsync(c => c.TeacherId == teacherId && c.ClassName == className))
            { TempData["Info"] = $"{teacher.FirstName} is already assigned to {className}."; return RedirectToAction(nameof(Index)); }

            _db.TeacherClasses.Add(new TeacherClass { TeacherId = teacherId, ClassName = className });
            // First assignment also becomes the teacher's form class.
            teacher.AssignedClass ??= className;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{teacher.FirstName} {teacher.LastName} assigned to {className}.";
            return RedirectToAction(nameof(Index));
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
            return RedirectToAction(nameof(Index));
        }
    }
}
