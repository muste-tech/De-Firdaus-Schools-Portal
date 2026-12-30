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

            var enrolled = 0;

            // NOTE: students are NOT auto-enrolled into the whole curriculum here.
            // The teacher's ticked subjects (StudentSubjects.IsActive) are the
            // student's chosen offer and must survive restarts — re-enrolling
            // everyone on every start would undo their choices and put every
            // subject back on each report card. New students get their default
            // offer from EnrolStudentAsync at enrolment time instead.

            if (created > 0 || enrolled > 0)
                logger.LogInformation(
                    "Subject catalogue synced: {Subjects} subject row(s) created, {Enrolments} student enrolment(s) added.",
                    created, enrolled);
        }

        /// <summary>
        /// The subject names a student in <paramref name="className"/>/(<paramref name="arm"/>)
        /// starts out offering: the whole class curriculum for Primary/JSS, and
        /// core + arm subjects for Senior Secondary.
        /// </summary>
        public static string[] DefaultOfferedFor(string? className, string? arm) =>
            SchoolClasses.IsSeniorSecondary(className)
                ? SeniorSecondarySubjects.OfferedFor(arm)
                : CurriculumCatalog.SubjectsFor(className);

        /// <summary>
        /// Gives one student the subject rows they should start out offering
        /// (their class curriculum; for SS, their core + arm). Used on enrolment
        /// and when a student changes class/arm. Returns new rows added.
        /// </summary>
        public static async Task<int> EnrolStudentAsync(
            ApplicationDbContext db, int studentId, string className, string? arm = null, CancellationToken ct = default)
        {
            var wantedNames = DefaultOfferedFor(className, arm);

            var subjectIds = await db.Subjects
                .Where(s => s.ClassName == className && s.IsActive && wantedNames.Contains(s.Name))
                .Select(s => s.Id)
                .ToListAsync(ct);

            if (subjectIds.Count == 0) return 0;

            var existing = await db.StudentSubjects
                .Where(ss => ss.StudentId == studentId && ss.Term == "" && subjectIds.Contains(ss.SubjectId))
                .ToListAsync(ct);

            var added = 0;
            foreach (var subjectId in subjectIds.Except(existing.Select(o => o.SubjectId)))
            {
                db.StudentSubjects.Add(new StudentSubject
                {
                    StudentId = studentId,
                    SubjectId = subjectId,
                    IsActive  = true,
                    Term      = ""
                });
                added++;
            }

            // Rows that existed but were inactive (e.g. the student moved onto this
            // arm/class after having them unticked) come back on.
            foreach (var offer in existing.Where(o => !o.IsActive))
            {
                offer.IsActive = true;
                added++;
            }

            if (added > 0) await db.SaveChangesAsync(ct);
            return added;
        }

        /// <summary>
        /// All enrolment rows for one student (any term). Rows with <c>Term == ""</c> are
        /// the enrolment default; rows with a term set belong to that term's card only.
        /// </summary>
        public static async Task<List<StudentSubject>> OffersForAsync(
            ApplicationDbContext db, int studentId, CancellationToken ct = default) =>
            await db.StudentSubjects
                .Include(ss => ss.Subject)
                .Where(ss => ss.StudentId == studentId && ss.Subject != null)
                .ToListAsync(ct);

        /// <summary>
        /// The subjects one student currently offers (active enrolments), in curriculum
        /// order. Falls back to the class curriculum when the database has not been
        /// synced yet, so screens never come up empty.
        ///
        /// Offer choices are PER TERM: when <paramref name="term"/> is given, that term's
        /// own rows win; if none exist yet, the "" default rows apply. Seeding another
        /// term's rows must never rewrite this term's choices.
        /// </summary>
        public static async Task<List<Subject>> ForStudentAsync(
            ApplicationDbContext db, Student student, string? term = null, CancellationToken ct = default)
        {
            var allRows = await OffersForAsync(db, student.Id, ct);
            var rows = EffectiveRows(allRows, term);

            var offered = rows.Where(ss => ss.IsActive).Select(ss => ss.Subject!).ToList();

            if (rows.Count == 0)
            {
                // Fall back to the full default offer ONLY for a student who has no
                // enrolment rows at all in the effective set (never enrolled /
                // database not synced yet). Rows that all exist but are inactive are
                // a deliberate choice, so the empty list stands and their report card
                // correctly shows no unticked subjects.
                if (allRows.Count == 0)
                {
                    return DefaultOfferedFor(student.ClassName, student.Arm)
                        .Select(name => new Subject { Name = name, ClassName = student.ClassName })
                        .ToList();
                }
            }

            var order = CurriculumCatalog.SubjectsFor(student.ClassName).ToList();
            return offered
                .OrderBy(s => order.FindIndex(n => string.Equals(n, s.Name, StringComparison.OrdinalIgnoreCase)) is var i && i >= 0 ? i : int.MaxValue)
                .ThenBy(s => s.Name)
                .ToList();
        }

        /// <summary>
        /// EVERY subject in the student's current class curriculum (the full present
        /// school curriculum for that class), in report order — with the database
        /// Subject row reused when one exists so ids stay real.
        ///
        /// This is the picker's source in the report-card entry screen: a teacher sees
        /// the whole class curriculum, ticked for the subjects this student already
        /// offers, and can tick/untick to choose what this class/student is actually
        /// offering this term. Previously the entry screen only showed subjects already
        /// enrolled at admission, so a subject nobody had ticked could never be scored.
        /// </summary>
        public static async Task<List<Subject>> FullCurriculumForAsync(
            ApplicationDbContext db, Student student, CancellationToken ct = default)
        {
            var names = CurriculumCatalog.SubjectsFor(student.ClassName);

            var rows = await db.Subjects
                .Where(s => s.ClassName == student.ClassName && s.IsActive)
                .ToListAsync(ct);

            var byName = rows
                .GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            return names
                .Select(name => byName.TryGetValue(name, out var row)
                    ? row
                    : new Subject { Name = name, ClassName = student.ClassName })
                .ToList();
        }

        /// <summary>
        /// The rows that decide what a student offers for <paramref name="term"/>: the
        /// term's own rows if any exist, otherwise the enrolment-default ("") rows.
        /// </summary>
        public static List<StudentSubject> EffectiveRows(IEnumerable<StudentSubject> allRows, string? term)
        {
            var list = allRows.ToList();
            if (string.IsNullOrWhiteSpace(term)) return list;
            var forTerm = list.Where(ss => string.Equals(ss.Term, term, StringComparison.OrdinalIgnoreCase)).ToList();
            return forTerm.Count > 0
                ? forTerm
                : list.Where(ss => string.IsNullOrWhiteSpace(ss.Term)).ToList();
        }

        /// <summary>
        /// Sets a student's offered subjects for ONE term to exactly
        /// <paramref name="selectedSubjectNames"/> (matched against the class curriculum).
        /// Subjects dropped this way are marked inactive, not deleted, so past scores keep
        /// pointing at their enrolment row. The choice is stored on term-specific rows:
        /// saving 2nd Term creates/updates 2nd-Term rows only and can never touch the
        /// choice (or scores) of 1st Term. Returns how many offers changed.
        /// </summary>
        public static async Task<int> SetOfferedSubjectsAsync(
            ApplicationDbContext db, int studentId, string className, string term,
            IEnumerable<string> selectedSubjectNames, CancellationToken ct = default)
        {
            // Make sure the Subject rows exist first (a fresh class may not be synced yet).
            var curriculum = CurriculumCatalog.SubjectsFor(className);
            var existingSubjects = await db.Subjects
                .Where(s => s.ClassName == className)
                .ToListAsync(ct);

            foreach (var name in curriculum)
            {
                if (!existingSubjects.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    var created = new Subject { Name = name, ClassName = className, IsActive = true };
                    db.Subjects.Add(created);
                    existingSubjects.Add(created);
                }
            }
            await db.SaveChangesAsync(ct);

            var wanted = new HashSet<int>(existingSubjects
                .Where(s => selectedSubjectNames.Any(n => string.Equals(n, s.Name, StringComparison.OrdinalIgnoreCase)))
                .Select(s => s.Id));

            var allOffers = await db.StudentSubjects
                .Where(ss => ss.StudentId == studentId)
                .ToListAsync(ct);

            // This term's own rows. On the FIRST save for a term there are none yet, so
            // seed them from the enrolment default (later saves then only ever touch
            // this term's rows — other terms keep their own choices untouched).
            var offers = allOffers
                .Where(ss => string.Equals(ss.Term, term, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (offers.Count == 0)
            {
                var seed = allOffers.Where(ss => string.IsNullOrWhiteSpace(ss.Term)).ToList();
                foreach (var row in seed)
                {
                    var copy = new StudentSubject
                    {
                        StudentId = row.StudentId,
                        SubjectId = row.SubjectId,
                        IsActive  = row.IsActive,
                        Term      = term
                    };
                    db.StudentSubjects.Add(copy);
                    offers.Add(copy);
                }
            }

            var changed = 0;
            foreach (var offer in offers)
            {
                var shouldOffer = wanted.Contains(offer.SubjectId);
                if (offer.IsActive != shouldOffer) { offer.IsActive = shouldOffer; changed++; }
            }

            foreach (var subjectId in wanted)
            {
                if (offers.Any(o => o.SubjectId == subjectId)) continue;
                db.StudentSubjects.Add(new StudentSubject { StudentId = studentId, SubjectId = subjectId, IsActive = true, Term = term });
                changed++;
            }

            if (changed > 0) await db.SaveChangesAsync(ct);
            return changed;
        }

        // ---- internals ------------------------------------------------

        private static async Task<int> EnrolAllStudentsAsync(ApplicationDbContext db, CancellationToken ct)
        {
            var students = await db.Students
                .Where(s => s.IsActive)
                .Select(s => new { s.Id, s.ClassName, s.Arm })
                .ToListAsync(ct);

            var subjectIds = await db.Subjects
                .Where(s => s.IsActive)
                .Select(s => new { s.Id, s.ClassName, s.Name })
                .ToListAsync(ct);

            var existing = await db.StudentSubjects
                .Select(ss => new { ss.StudentId, ss.SubjectId })
                .ToListAsync(ct);

            var have = existing.Select(e => (e.StudentId, e.SubjectId)).ToHashSet();
            var added = 0;

            // SS students get core + their arm only — not every SS subject in the catalogue.
            var wantedByClass = SchoolClasses.All.ToDictionary(
                c => c, c => new HashSet<string>(CurriculumCatalog.SubjectsFor(c), StringComparer.OrdinalIgnoreCase));

            foreach (var student in students)
            {
                var wantedNames = SchoolClasses.IsSeniorSecondary(student.ClassName)
                    ? new HashSet<string>(SeniorSecondarySubjects.OfferedFor(student.Arm), StringComparer.OrdinalIgnoreCase)
                    : wantedByClass[student.ClassName];

                foreach (var subject in subjectIds.Where(s => s.ClassName == student.ClassName && wantedNames.Contains(s.Name)))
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
