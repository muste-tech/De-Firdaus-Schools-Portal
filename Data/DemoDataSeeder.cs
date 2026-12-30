using DeFirdausPortal.Curriculum;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Data
{
    /// <summary>
    /// Creates a full set of demo accounts and believable class data so every page can be
    /// reviewed without entering anything by hand. Idempotent: safe to run on every start.
    ///
    /// Teacher and Student demo accounts all use <see cref="DemoPassword"/>.
    ///
    /// Admin, Proprietor and Secretary are each limited to a single account in this school.
    /// The seeder therefore never creates a second one: if that role already has an account
    /// (the real school account, or a previous demo run) it is reused as-is and its password
    /// is left untouched. On a completely empty database the demo account fills the slot.
    /// </summary>
    public static class DemoDataSeeder
    {
        // Satisfies the Identity policy (length 8, digit, upper, lower).
        public const string DemoPassword = "Demo1234!";
        private const string DemoDomain = "@demo.defirdaus.local";
        private const string DemoClass  = "JSS 2";
        private const string AdmissionPrefix = "DFES/DEMO/";

        public static async Task SeedAsync(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            ILogger logger)
        {
            try
            {
                await SeedStaffAsync(db, userManager, logger);
                await SeedStudentsAsync(db, userManager, logger);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Demo data seeding failed. The app will still start.");
            }
        }

        /// <summary>Academic session running September–August, matching the teacher screens.</summary>
        private static string CurrentSession()
        {
            var now   = DateTime.Now;
            var start = now.Month >= 9 ? now.Year : now.Year - 1;
            return $"{start}/{start + 1}";
        }

        /// <summary>
        /// Guarantees the single account for a singleton role without ever creating a second.
        /// If the role is already taken, that existing account is returned and left alone —
        /// the seeder must not hijack or reset the school's real Admin/Proprietor/Secretary.
        /// </summary>
        private static async Task<ApplicationUser?> EnsureSingletonAsync(
            UserManager<ApplicationUser> userManager, ILogger logger, string role, string demoName)
        {
            var existing = await userManager.GetUsersInRoleAsync(role);
            if (existing.Count > 0)
                return existing.First();

            logger.LogInformation("No {Role} exists yet; creating the demo account for that slot.", role);
            return await EnsureUserAsync(userManager, logger, $"{role.ToLowerInvariant()}{DemoDomain}", demoName, role);
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager, ILogger logger,
            string email, string fullName, string role)
        {
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                // Demo accounts created under an older password policy may no longer match
                // DemoPassword — reset them so every demo login works with the shown password.
                // Only @demo.defirdaus.local accounts are touched; real school accounts never are.
                if (email.EndsWith(DemoDomain, StringComparison.OrdinalIgnoreCase) &&
                    !await userManager.CheckPasswordAsync(existing, DemoPassword))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(existing);
                    var reset = await userManager.ResetPasswordAsync(existing, token, DemoPassword);
                    if (reset.Succeeded)
                    {
                        existing.MustChangePassword = false;
                        await userManager.UpdateAsync(existing);
                        logger.LogInformation("Demo password refreshed for {Email}.", email);
                    }
                }
                return existing;
            }

            var user = new ApplicationUser
            {
                FullName       = fullName,
                UserName       = email,
                Email          = email,
                Role           = role,
                IsActive       = true,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create demo user {email}: " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Demo account created: {Email} ({Role})", email, role);
            return user;
        }

        private static async Task SeedStaffAsync(
            ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
        {
            // Admin, Proprietor and Secretary are singleton roles: exactly one account each.
            // Reuse whatever already holds the slot instead of creating a duplicate.
            await EnsureSingletonAsync(userManager, logger, Roles.Admin,      "Demo Administrator");
            await EnsureSingletonAsync(userManager, logger, Roles.Proprietor, "Demo Proprietor");
            await EnsureSingletonAsync(userManager, logger, Roles.Secretary,  "Demo Secretary");

            var teacherUser = await EnsureUserAsync(userManager, logger,
                $"teacher{DemoDomain}", "Demo Teacher (JSS 2)", Roles.Teacher);

            // Teacher profile + class assignment, so attendance and report cards are usable.
            var teacher = await db.Teachers.FirstOrDefaultAsync(t => t.UserId == teacherUser.Id);
            if (teacher == null)
            {
                teacher = new Teacher
                {
                    UserId        = teacherUser.Id,
                    StaffNo       = "DFES-STF-DEMO",
                    FirstName     = "Demo",
                    LastName      = "Teacher",
                    Gender        = "Female",
                    Department    = "Junior Secondary",
                    Designation   = "Class Teacher",
                    DateJoined    = DateTime.Today.AddYears(-2),
                    IsActive      = true,
                    AssignedClass = DemoClass,
                    Subjects      = "Mathematics, Basic Science"
                };
                db.Teachers.Add(teacher);
                await db.SaveChangesAsync();
            }
            else if (string.IsNullOrWhiteSpace(teacher.AssignedClass))
            {
                teacher.AssignedClass = DemoClass;
                await db.SaveChangesAsync();
            }

            if (!await db.TeacherClasses.AnyAsync(c => c.TeacherId == teacher.Id && c.ClassName == DemoClass))
            {
                db.TeacherClasses.Add(new TeacherClass { TeacherId = teacher.Id, ClassName = DemoClass });
                await db.SaveChangesAsync();
            }
        }

        private static async Task SeedStudentsAsync(
            ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
        {
            var session = CurrentSession();

            // Already seeded? Reuse the existing students, then fill in anything a later
            // feature needs (subject offers, scores, attendance) that is still missing.
            var existing = await db.Students
                .Where(s => s.AdmissionNo.StartsWith(AdmissionPrefix))
                .OrderBy(s => s.AdmissionNo)
                .ToListAsync();

            if (existing.Count > 0)
            {
                logger.LogInformation("Demo students already exist — topping up subject offers and scores.");
                await SeedResultsAndAttendanceAsync(db, existing, session, logger);
                await SeedOnePerClassAsync(db, userManager, session, logger);
                return;
            }

            var people = new (string First, string Last, string Gender, string Guardian)[]
            {
                ("Aisha",   "Bello",    "Female", "Mr. Bello Adeyemi"),
                ("Ibrahim", "Yusuf",    "Male",   "Mrs. Yusuf Halima"),
                ("Chidera", "Okonkwo",  "Female", "Mr. Okonkwo Peter"),
                ("Fatima",  "Abdullahi","Female", "Alhaji Abdullahi"),
                ("Tunde",   "Adewale",  "Male",   "Mrs. Adewale Funke"),
                ("Zainab",  "Sulaiman", "Female", "Mr. Sulaiman Musa")
            };

            var students = new List<Student>();

            for (var i = 0; i < people.Length; i++)
            {
                var p = people[i];
                var email = i == 0
                    ? $"student{DemoDomain}"                       // the advertised demo student
                    : $"student{i + 1}{DemoDomain}";

                var user = await EnsureUserAsync(userManager, logger,
                    email, $"{p.First} {p.Last}", Roles.Student);

                var student = new Student
                {
                    UserId       = user.Id,
                    AdmissionNo  = $"{AdmissionPrefix}{i + 1:D4}",
                    FirstName    = p.First,
                    LastName     = p.Last,
                    MiddleName   = "",
                    Gender       = p.Gender,
                    DateOfBirth  = DateTime.Today.AddYears(-12 - (i % 3)),
                    Address      = "43 Fatokun Estate, Apata, Ibadan",
                    PhoneNumber  = "0800000000" + i,
                    ParentName   = p.Guardian,
                    ParentPhone  = "0803000000" + i,
                    ClassName    = DemoClass,
                    Section      = "A",
                    Session      = session,
                    Religion     = i % 2 == 0 ? "Islam" : "Christianity",
                    IsActive     = true,
                    EnrolledAt   = DateTime.UtcNow.AddMonths(-8)
                };
                db.Students.Add(student);
                students.Add(student);
            }

            await db.SaveChangesAsync();

            await SeedResultsAndAttendanceAsync(db, students, session, logger);
            await SeedOnePerClassAsync(db, userManager, session, logger);

            logger.LogInformation("Demo data seeded: {Count} students, three terms of results and attendance.", students.Count);
        }

        /// <summary>
        /// One test student in EVERY class (Basic 1–6, JSS 1–3, SS 1–3) so each class list,
        /// attendance register and report-card screen can be exercised, with SS students on the
        /// Science arm. Admission numbers use the DEMO/TEST prefix so they stay clearly separate
        /// from the JSS 2 demo set. Idempotent: skips any class that already has a TEST student.
        /// </summary>
        private static async Task SeedOnePerClassAsync(
            ApplicationDbContext db, UserManager<ApplicationUser> userManager, string session, ILogger logger)
        {
            const string testPrefix = "DFES/TEST/";

            var existing = await db.Students
                .Where(s => s.AdmissionNo.StartsWith(testPrefix))
                .Select(s => s.ClassName)
                .ToListAsync();

            var added = new List<Student>();
            var n = 0;

            foreach (var cls in SchoolClasses.All)
            {
                if (existing.Contains(cls)) continue;
                n++;

                var email = $"test.{cls.Replace(" ", "")}{DemoDomain}".ToLowerInvariant();
                var user = await EnsureUserAsync(userManager, logger, email,
                    $"Test {cls} Student", Roles.Student);

                var student = new Student
                {
                    UserId      = user.Id,
                    AdmissionNo = $"{testPrefix}{n:D4}",
                    FirstName   = "Test",
                    LastName    = cls,
                    MiddleName  = "Student",
                    Gender      = n % 2 == 0 ? "Female" : "Male",
                    DateOfBirth = DateTime.Today.AddYears(SchoolClasses.IsSeniorSecondary(cls) ? -15 : SchoolClasses.IsSecondary(cls) ? -12 : -8),
                    Address     = "1 Test Street, Ibadan",
                    PhoneNumber = "0800000010" + n,
                    ParentName  = "Test Guardian",
                    ParentPhone = "0803000010" + n,
                    ClassName   = cls,
                    Section     = "A",
                    Arm         = SchoolClasses.IsSeniorSecondary(cls) ? "Science" : "",
                    Session     = session,
                    Religion    = "Islam",
                    IsActive    = true,
                    EnrolledAt  = DateTime.UtcNow.AddMonths(-2)
                };
                db.Students.Add(student);
                added.Add(student);
            }

            if (added.Count == 0) return;

            await db.SaveChangesAsync();

            foreach (var student in added)
                await SubjectCatalog.EnrolStudentAsync(db, student.Id, student.ClassName, student.Arm);

            logger.LogInformation("Seeded {Count} test student(s), one per class with no test student yet.", added.Count);
        }

        /// <summary>
        /// Scores, behaviour cards and attendance for the demo students. Safe to run against
        /// students that already exist: it only fills in terms that have no scores yet, and only
        /// adds attendance when the register is empty.
        /// </summary>
        private static async Task SeedResultsAndAttendanceAsync(
            ApplicationDbContext db, List<Student> students, string session, ILogger logger)
        {
            var subjects = CurriculumCatalog.SubjectsFor(DemoClass);
            var studentIds = students.Select(s => s.Id).ToList();

            // ── Subject offers ─────────────────────────────────────
            // Make sure each student is enrolled in their class's subjects before scoring.
            foreach (var student in students)
                await SubjectCatalog.EnrolStudentAsync(db, student.Id, student.ClassName);

            // Enrolment-default rows only (Term == "") — per-term rows created later
            // by a teacher must not duplicate subjects when seeding demo scores.
            var offered = await db.StudentSubjects
                .Include(ss => ss.Subject)
                .Where(ss => studentIds.Contains(ss.StudentId) && ss.Term == "")
                .ToListAsync();

            // Which terms already have scores, so re-running never duplicates them.
            var scoredTerms = (await db.Results
                    .Where(r => studentIds.Contains(r.StudentId) && r.Session == session)
                    .Select(r => new { r.StudentId, r.Term })
                    .Distinct()
                    .ToListAsync())
                .Select(x => (x.StudentId, x.Term))
                .ToHashSet();

            var existingCards = (await db.ReportCards
                    .Where(c => studentIds.Contains(c.StudentId) && c.Session == session)
                    .Select(c => new { c.StudentId, c.Term })
                    .ToListAsync())
                .Select(x => (x.StudentId, x.Term))
                .ToHashSet();

            // ── Scores + behaviour cards for all three terms ───────
            foreach (var (student, si) in students.Select((s, idx) => (s, idx)))
            {
                var mySubjects = offered
                    .Where(o => o.StudentId == student.Id && o.Subject != null)
                    .OrderBy(o => Array.IndexOf(subjects, o.Subject!.Name))
                    .ToList();

                foreach (var term in Terms.All)
                {
                    var termIndex = Array.IndexOf(Terms.All, term);
                    var totals = new List<decimal>();

                    if (!scoredTerms.Contains((student.Id, term)))
                    {
                        for (var j = 0; j < mySubjects.Count; j++)
                        {
                            // Deterministic, plausible spread: 42–92 depending on student and subject.
                            var score = 58 + (si * 5) + ((j * 7) % 15) + (termIndex * 2);
                            score = Math.Clamp(score, 42, 92);

                            var ca   = Math.Round(score * 0.3m, 0);   // out of 30
                            var exam = score - ca;                    // out of 70
                            var total = ca + exam;

                            db.Results.Add(new Result
                            {
                                StudentId        = student.Id,
                                StudentSubjectId = mySubjects[j].Id,
                                Subject          = mySubjects[j].Subject!.Name,
                                ClassName        = student.ClassName,
                                Term             = term,
                                Session          = session,
                                CA               = ca,
                                Exam             = exam,
                                Total            = total,
                                Grade            = Grades.Letter(total),
                                Remark           = Grades.SubjectRemark(total),
                                EnteredBy        = "Demo Teacher"
                            });

                            totals.Add(total);
                        }
                    }
                    else
                    {
                        totals.AddRange(await db.Results
                            .Where(r => r.StudentId == student.Id && r.Term == term && r.Session == session)
                            .Select(r => r.Total)
                            .ToListAsync());
                    }

                    // ── Behaviour + published report card ──────────
                    if (existingCards.Contains((student.Id, term))) continue;

                    var average = totals.Count == 0 ? 0 : Math.Round(totals.Sum() / totals.Count, 2);
                    var rate    = 3 + ((si + termIndex) % 3);     // 3–5

                    db.ReportCards.Add(new ReportCard
                    {
                        StudentId        = student.Id,
                        ClassName        = student.ClassName,
                        Term             = term,
                        Session          = session,
                        Punctuality      = Math.Clamp(rate, 1, 5),
                        Neatness         = Math.Clamp(rate, 1, 5),
                        Politeness       = Math.Clamp(rate, 1, 5),
                        Honesty          = Math.Clamp(rate + 1, 1, 5),
                        Cooperation      = Math.Clamp(rate, 1, 5),
                        Leadership       = Math.Clamp(rate - 1, 1, 5),
                        Handwriting      = Math.Clamp(rate, 1, 5),
                        VerbalFluency    = Math.Clamp(rate, 1, 5),
                        Sports           = Math.Clamp(rate, 1, 5),
                        Creativity       = Math.Clamp(rate + 1, 1, 5),
                        HandlingTools    = Math.Clamp(rate, 1, 5),
                        TeacherRemark    = Grades.AutoTeacherRemark(average, student.FirstName),
                        ProprietorRemark = Grades.AutoProprietorRemark(average),
                        IsPublished      = true,
                        EnteredBy        = "Demo Teacher",
                        CreatedAt        = DateTime.UtcNow.AddMonths(-3 + termIndex),
                        UpdatedAt        = DateTime.UtcNow.AddMonths(-3 + termIndex)
                    });
                }
            }

            await db.SaveChangesAsync();

            // ── Attendance: a full term of weekdays, so weekly + term views have data ──
            var hasAttendance = await db.Attendances.AnyAsync(a => studentIds.Contains(a.StudentId));
            if (!hasAttendance)
            {
                var day = DateTime.Today;
                var marked = 0;
                while (marked < 60)
                {
                    if (day.DayOfWeek != DayOfWeek.Saturday && day.DayOfWeek != DayOfWeek.Sunday)
                    {
                        foreach (var (student, si) in students.Select((s, idx) => (s, idx)))
                        {
                            // Deterministic pattern: a couple of absences and lates per class.
                            var status = ((day.Day + si) % 9) switch
                            {
                                0 => "Absent",
                                4 => "Late",
                                _ => "Present"
                            };

                            db.Attendances.Add(new AttendanceRecord
                            {
                                StudentId = student.Id,
                                ClassName = student.ClassName,
                                Date      = day.Date,
                                WeekStart = AttendanceService.WeekStartFor(day),
                                Status    = status,
                                MarkedBy  = "Demo Teacher",
                                Term      = Terms.Third,
                                Session   = session
                            });
                        }
                        marked++;
                    }
                    day = day.AddDays(-1);
                }

                await db.SaveChangesAsync();
            }

            // ── Fold the register into each term-3 report card ──────
            // The sheet shows stored totals, so seed them the same way the app does.
            foreach (var student in students)
            {
                await AttendanceService.SyncToReportCardAsync(
                    db, student.Id, student.ClassName, Terms.Third, session);
            }
        }
    }
}
