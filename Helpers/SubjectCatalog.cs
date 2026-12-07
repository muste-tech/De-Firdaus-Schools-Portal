using DeFirdausPortal.Curriculum;
using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// Keeps the Subjects table in step with the curriculum files, and gives every student the
    /// subject rows for the class they are in.
    ///
    /// The curriculum files stay the source of truth for what a class offers; this helper copies
    /// that list into the database once and then reuses the rows, so scores can point at a real
    /// subject the student actually offers.
    /// </summary>
    public static class SubjectCatalog
    {
        /// <summary>
        /// Makes sure every class curriculum has its subject rows, and that every active student
        /// offers the subjects of their current class. Safe to call on every start: it only
        /// inserts what is missing.
        /// </summary>
        public static async Task SyncAsync(ApplicationDbContext db, ILogger logger, CancellationToken ct = default)
        {
            var created = 0;

            // 1. One Subject row per (class, subject) in the curriculum files.
            foreach (var cls in SchoolClasses.All)
            {
                var names = CurriculumCatalog.SubjectsFor(cls);

                var existing = await db.Subjects
                    .Where(s => s.ClassName == cls)
                    .Select(s => s.Name)
                    .ToListAsync(ct);

                foreach (var name in names)
                {
                    if (existing.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;

                    db.Subjects.Add(new Subject { Name = name, ClassName = cls, IsActive = true });
                    created++;
                }
            }

            if (created > 0) await db.SaveChangesAsync(ct);

            // 2. Every active student offers their class's subjects.
            var enrolled = await EnrolAllStudentsAsync(db, ct);

            if (created > 0 || enrolled > 0)
                logger.LogInformation(
                    "Subject catalogue synced: {Subjects} subject row(s) created, {Enrolments} student enrolment(s) added.",
                    created, enrolled);
        }

        /// <summary>
        /// Gives one student the subject rows for a class. Used on enrolment and when a student
        /// changes class. Returns the number of new <see cref="StudentSubject"/> rows.
        /// </summary>
        public static async Task<int> EnrolStudentAsync(
            ApplicationDbContext db, int studentId, string className, CancellationToken ct = default)
        {
            var subjectIds = await db.Subjects
                .Where(s => s.ClassName == className && s.IsActive)
                .Select(s => s.Id)
                .ToListAsync(ct);

            if (subjectIds.Count == 0) return 0;

            var already = await db.StudentSubjects
                .Where(ss => ss.StudentId == studentId && subjectIds.Contains(ss.SubjectId))
                .Select(ss => ss.SubjectId)
                .ToListAsync(ct);

            var added = 0;
            foreach (var subjectId in subjectIds.Except(already))
            {
                db.StudentSubjects.Add(new StudentSubject
                {
                    StudentId = studentId,
                    SubjectId = subjectId,
                    IsActive  = true
                });
                added++;
            }

            if (added > 0) await db.SaveChangesAsync(ct);
            return added;
        }

        /// <summary>
        /// The subjects one student offers, in curriculum order. Falls back to the class
        /// curriculum when the database has not been synced yet, so screens never come up empty.
        /// </summary>
        public static async Task<List<Subject>> ForStudentAsync(
            ApplicationDbContext db, Student student, CancellationToken ct = default)
        {
            var offered = await db.StudentSubjects
                .Include(ss => ss.Subject)
                .Where(ss => ss.StudentId == student.Id && ss.IsActive && ss.Subject != null)
                .Select(ss => ss.Subject!)
                .ToListAsync(ct);

            if (offered.Count == 0)
            {
                // Not enrolled yet — return the class curriculum as transient rows.
                return CurriculumCatalog.SubjectsFor(student.ClassName)
                    .Select(name => new Subject { Name = name, ClassName = student.ClassName })
                    .ToList();
            }

            // Order to match the curriculum, then anything extra the student was given.
            var order = CurriculumCatalog.SubjectsFor(student.ClassName).ToList();
            return offered
                .OrderBy(s => order.FindIndex(n => string.Equals(n, s.Name, StringComparison.OrdinalIgnoreCase)) is var i && i >= 0 ? i : int.MaxValue)
                .ThenBy(s => s.Name)
                .ToList();
        }

        // ---- internals ------------------------------------------------

        private static async Task<int> EnrolAllStudentsAsync(ApplicationDbContext db, CancellationToken ct)
        {
            var students = await db.Students
                .Where(s => s.IsActive)
                .Select(s => new { s.Id, s.ClassName })
                .ToListAsync(ct);

            var subjectIds = await db.Subjects
                .Where(s => s.IsActive)
                .Select(s => new { s.Id, s.ClassName })
                .ToListAsync(ct);

            var existing = await db.StudentSubjects
                .Select(ss => new { ss.StudentId, ss.SubjectId })
                .ToListAsync(ct);

            var have = existing.Select(e => (e.StudentId, e.SubjectId)).ToHashSet();
            var added = 0;

            foreach (var student in students)
            {
                foreach (var subject in subjectIds.Where(s => s.ClassName == student.ClassName))
                {
                    if (have.Contains((student.Id, subject.Id))) continue;

                    db.StudentSubjects.Add(new StudentSubject
                    {
                        StudentId = student.Id,
                        SubjectId = subject.Id,
                        IsActive  = true
                    });
                    added++;
                }
            }

            if (added > 0) await db.SaveChangesAsync(ct);
            return added;
        }
    }
}
