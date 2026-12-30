using DeFirdausPortal.Curriculum;
using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeFirdausPortal.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherController : Controller
    {
        private readonly ApplicationDbContext         _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public TeacherController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        { _db = db; _userManager = userManager; }

        // ---- Helpers ------------------------------------------------

        private async Task<Teacher?> GetTeacherAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;
            return await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == user.Id);
        }

        /// <summary>
        /// Every class this teacher may work with. Admin/Proprietor assignments come from
        /// TeacherClasses; a teacher with none falls back to their legacy single AssignedClass.
        /// </summary>
        private async Task<List<string>> GetMyClassesAsync(Teacher? teacher)
        {
            if (teacher == null) return new List<string>();

            var assigned = await _db.TeacherClasses
                .Where(c => c.TeacherId == teacher.Id)
                .Select(c => c.ClassName)
                .ToListAsync();

            if (assigned.Count == 0 && !string.IsNullOrWhiteSpace(teacher.AssignedClass))
                assigned.Add(teacher.AssignedClass);

            return assigned.Distinct().OrderBy(c => Array.IndexOf(SchoolClasses.All, c)).ToList();
        }

        /// <summary>Nigerian academic session runs September to August.</summary>
        private static string CurrentSession()
        {
            var now   = DateTime.Now;
            var start = now.Month >= 9 ? now.Year : now.Year - 1;
            return $"{start}/{start + 1}";
        }

        // ---- Dashboard ----------------------------------------------

        public async Task<IActionResult> Dashboard()
        {
            var teacher    = await GetTeacherAsync();
            var myClasses  = await GetMyClassesAsync(teacher);

            ViewBag.Teacher       = teacher;
            ViewBag.AssignedClass = teacher?.AssignedClass ?? "";
            ViewBag.MyClasses     = myClasses;
            // Per-class roster sizes for the "My classes" table.
            var rosterCounts = new Dictionary<string, int>();
            foreach (var cls in myClasses)
                rosterCounts[cls] = await _db.Students.CountAsync(s => s.ClassName == cls && s.IsActive);
            ViewBag.RosterCounts  = rosterCounts;
            ViewBag.TotalStudents = myClasses.Count == 0 ? 0
                : await _db.Students.CountAsync(s => myClasses.Contains(s.ClassName) && s.IsActive);
            ViewBag.TodayDate     = DateTime.Today;
            ViewBag.AlreadyMarked = myClasses.Count > 0 &&
                await _db.Attendances.AnyAsync(a => myClasses.Contains(a.ClassName) && a.Date.Date == DateTime.Today);
            ViewBag.ReportCards   = myClasses.Count == 0 ? 0
                : await _db.ReportCards.CountAsync(r => myClasses.Contains(r.ClassName) && r.Session == CurrentSession());
            return View();
        }

        // ---- Attendance ---------------------------------------------

        /// <summary>
        /// One row per active student in the chosen class, for the chosen day.
        /// Anything already saved for that day is pre-selected so it can be corrected.
        /// </summary>
        public async Task<IActionResult> MarkAttendance(string? className, string? date)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            if (myClasses.Count == 0)
            { TempData["Error"] = "You have no assigned class yet. Ask the admin or proprietor to assign you one."; return RedirectToAction("Dashboard"); }

            var selected = !string.IsNullOrWhiteSpace(className) && myClasses.Contains(className)
                ? className
                : myClasses[0];

            var day = DateTime.TryParse(date, out var parsed) ? parsed.Date : DateTime.Today;

            var students = await _db.Students
                .Where(s => s.ClassName == selected && s.IsActive)
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .ToListAsync();

            var savedRows = await _db.Attendances
                .Where(a => a.ClassName == selected && a.Date.Date == day)
                .ToListAsync();
            var saved = savedRows.ToDictionary(a => a.StudentId, a => a.Status);

            // Remember the term (and session) this day was actually saved under, so
            // correcting an old register re-saves into the same term instead of
            // quietly moving the day to 1st Term. A brand-new register defaults to
            // the school's current term for that date.
            var savedTerm    = savedRows.Select(a => a.Term).FirstOrDefault(t => Terms.All.Contains(t ?? ""));
            var savedSession = savedRows.Select(a => a.Session).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));

            ViewBag.Teacher   = teacher;
            ViewBag.MyClasses = myClasses;
            ViewBag.ClassName = selected;
            ViewBag.Day       = day;
            ViewBag.Saved     = saved;
            ViewBag.Terms     = Terms.All;
            ViewBag.SelectedTerm    = savedTerm ?? PortalLookup.CurrentSchoolTerm(day);
            ViewBag.SelectedSession = savedSession ?? CurrentSession();
            ViewBag.Session   = CurrentSession();
            ViewBag.AlreadyMarked = saved.Count > 0;
            return View(students);
        }

        /// <summary>
        /// Saves the day's attendance as a per-student upsert: only the students actually
        /// marked in this submission are inserted/updated. Students left unmarked keep any
        /// status saved earlier that day — so reopening the page in a second tab and saving
        /// a blank form can never wipe the existing register. Fields are keyed per student
        /// (status_{id}) so each row has its own radio group.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAttendance(
            string className, string term, string session, string day, IFormCollection form)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            if (teacher == null || !myClasses.Contains(className))
            { TempData["Error"] = "You are not assigned to that class."; return RedirectToAction("Dashboard"); }

            var date = DateTime.TryParse(day, out var parsed) ? parsed.Date : DateTime.Today;
            if (date > DateTime.Today)
            { TempData["Error"] = "You cannot mark attendance for a future date."; return RedirectToAction("MarkAttendance", new { className }); }

            var students = await _db.Students
                .Where(s => s.ClassName == className && s.IsActive)
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);
            var saved = 0;
            var markedIds = new List<int>();
            var movedFrom = new List<(int StudentId, string ClassName, string Term, string Session)>();

            foreach (var student in students)
            {
                var raw = form[$"status_{student.Id}"].ToString();
                if (string.IsNullOrWhiteSpace(raw)) continue;           // unmarked: leave any saved status untouched
                if (raw != "Present" && raw != "Absent" && raw != "Late") continue;

                var existing = await _db.Attendances.FirstOrDefaultAsync(
                    a => a.StudentId == student.Id && a.Date.Date == date);

                if (existing != null)
                {
                    // Update in place so correcting a mistake never duplicates the row.
                    // Remember where the day used to belong: if the teacher moved it to
                    // another term/session, the OLD term's card must be recounted too.
                    if (!string.Equals(existing.Term, term, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(existing.Session, session, StringComparison.OrdinalIgnoreCase))
                    {
                        movedFrom.Add((student.Id, existing.ClassName, existing.Term, existing.Session));
                    }

                    existing.Status    = raw;
                    existing.ClassName = className;
                    existing.WeekStart = AttendanceService.WeekStartFor(date);
                    existing.MarkedBy  = user?.FullName ?? existing.MarkedBy;
                    existing.Term      = term;
                    existing.Session   = session;
                }
                else
                {
                    _db.Attendances.Add(new AttendanceRecord
                    {
                        StudentId = student.Id,
                        ClassName = className,
                        Date      = date,
                        WeekStart = AttendanceService.WeekStartFor(date),
                        Status    = raw,
                        MarkedBy  = user?.FullName ?? "",
                        Term      = term,
                        Session   = session
                    });
                }
                saved++;
                markedIds.Add(student.Id);
            }

            if (saved == 0)
            {
                // Nothing was marked in this submission. Existing attendance for the day
                // (e.g. saved moments ago from another tab) must be left exactly as it is.
                TempData["Info"] = "No student was marked, so nothing was changed.";
                return RedirectToAction("MarkAttendance", new { className, date = date.ToString("yyyy-MM-dd") });
            }

            await _db.SaveChangesAsync();

            // Keep the report sheet's term figures in step with the register, so the sheet never
            // has to count attendance rows when it is opened. Signed/published sheets are
            // locked (see ReportCard.IsLocked) and are not rewritten.
            foreach (var studentId in markedIds)
            {
                await AttendanceService.SyncToReportCardAsync(
                    _db, studentId, className, term, session);
            }

            // Days moved between terms/sessions: recount the term they left as well,
            // so its card stops counting a day that now belongs elsewhere.
            foreach (var (sid, cls, oldTerm, oldSession) in movedFrom.Distinct())
            {
                await AttendanceService.SyncToReportCardAsync(
                    _db, sid, cls, oldTerm, oldSession);
            }

            TempData["Success"] = $"Attendance saved for {saved} student{(saved == 1 ? "" : "s")} in {className}.";
            return RedirectToAction("MarkAttendance", new { className, date = date.ToString("yyyy-MM-dd") });
        }

        // ---- Attendance report --------------------------------------

        /// <summary>
        /// Per-student attendance for a class in one term: days opened, days present, late,
        /// absent and rate, plus the most recent week so a teacher can spot a pattern.
        /// </summary>
        public async Task<IActionResult> AttendanceHistory(string? className, string? term, string? session)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            var selected  = !string.IsNullOrWhiteSpace(className) && myClasses.Contains(className)
                ? className : myClasses.FirstOrDefault();

            var selectedTerm    = Terms.All.Contains(term ?? "") ? term! : Terms.Third;
            var selectedSession = string.IsNullOrWhiteSpace(session) ? CurrentSession() : session;

            if (selected == null)
            {
                ViewBag.Lesson = "You have no assigned class yet.";
                ViewBag.Teacher = teacher;
                ViewBag.MyClasses = myClasses;
                ViewBag.Terms = Terms.All;
                return View(new List<AttendanceRecord>());
            }

            var students = await _db.Students
                .Where(s => s.ClassName == selected && s.IsActive)
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .ToListAsync();

            var ids = students.Select(s => s.Id).ToList();

            // One query for the term's rows; the per-student figures are summed in memory.
            var records = await _db.Attendances
                .Where(a => ids.Contains(a.StudentId) && a.Term == selectedTerm && a.Session == selectedSession)
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            var summaries = students.Select(s =>
            {
                var mine = records.Where(r => r.StudentId == s.Id).ToList();
                return new
                {
                    Student = s,
                    Opened  = mine.Count,
                    Present = mine.Count(r => r.Status == "Present"),
                    Late    = mine.Count(r => r.Status == "Late"),
                    Absent  = mine.Count(r => r.Status == "Absent"),
                    Rate    = mine.Count == 0
                        ? 0
                        : Math.Round(mine.Count(r => r.CountsAsPresent) * 100m / mine.Count, 1),
                    LastWeek = mine
                        .GroupBy(r => r.WeekStart == default ? AttendanceService.WeekStartFor(r.Date) : r.WeekStart)
                        .OrderByDescending(g => g.Key)
                        .Select(g => new { Week = g.Key, Present = g.Count(x => x.CountsAsPresent), Total = g.Count() })
                        .FirstOrDefault()
                };
            }).OrderByDescending(x => x.Rate).ToList();

            ViewBag.Summary     = summaries;
            ViewBag.Teacher     = teacher;
            ViewBag.MyClasses   = myClasses;
            ViewBag.ClassName   = selected;
            ViewBag.Term        = selectedTerm;
            ViewBag.Session     = selectedSession;
            ViewBag.Terms       = Terms.All;
            ViewBag.Records     = records;
            return View(records);
        }

        // ---- Report card entry --------------------------------------

        /// <summary>
        /// Class list for one term. Each row shows how many subjects are scored, the total,
        /// whether the card is a draft or published, and whether the student/parent has opened it.
        /// </summary>
        public async Task<IActionResult> ReportCards(string? className, string? term, string? session)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            if (myClasses.Count == 0)
            { TempData["Error"] = "You have no assigned class yet."; return RedirectToAction("Dashboard"); }

            var selected = !string.IsNullOrWhiteSpace(className) && myClasses.Contains(className)
                ? className : myClasses[0];
            var selectedTerm    = Terms.All.Contains(term ?? "") ? term! : Terms.First;
            var selectedSession = string.IsNullOrWhiteSpace(session) ? CurrentSession() : session;

            var students = await _db.Students
                .Where(s => s.ClassName == selected && s.IsActive)
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .ToListAsync();

            var ids = students.Select(s => s.Id).ToList();

            var results = await _db.Results
                .Where(r => ids.Contains(r.StudentId) && r.Term == selectedTerm && r.Session == selectedSession)
                .ToListAsync();

            var cards = await _db.ReportCards
                .Where(c => ids.Contains(c.StudentId) && c.Term == selectedTerm && c.Session == selectedSession)
                .ToListAsync();

            var rows = students.Select(s =>
            {
                var mine  = results.Where(r => r.StudentId == s.Id).ToList();
                var total = mine.Sum(r => r.Total);
                return new
                {
                    Student  = s,
                    Subjects = mine.Count,
                    Total    = total,
                    Average  = mine.Count == 0 ? 0 : Math.Round(total / mine.Count, 2),
                    Card     = cards.FirstOrDefault(c => c.StudentId == s.Id)
                };
            }).ToList();

            ViewBag.Teacher      = teacher;
            ViewBag.MyClasses    = myClasses;
            ViewBag.ClassName    = selected;
            ViewBag.Term         = selectedTerm;
            ViewBag.Session      = selectedSession;
            ViewBag.Terms        = Terms.All;
            ViewBag.SubjectCount = CurriculumCatalog.SubjectsFor(selected).Length;
            return View(rows);
        }

        /// <summary>Entry form for one student: every subject in the class curriculum plus behaviour.</summary>
        public async Task<IActionResult> EnterReportCard(int studentId, string? term, string? session)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);

            var student = await _db.Students.FindAsync(studentId);
            if (student == null || teacher == null || !myClasses.Contains(student.ClassName))
            { TempData["Error"] = "That student is not in one of your classes."; return RedirectToAction("ReportCards"); }

            var selectedTerm    = Terms.All.Contains(term ?? "") ? term! : Terms.First;
            var selectedSession = string.IsNullOrWhiteSpace(session) ? CurrentSession() : session;

            // The picker is built over the FULL curriculum for this student's class,
            // ticked for the subjects they already offer. A scored-but-unticked subject
            // is NOT force-ticked: unticking it (and blanking its row) on save removes
            // the wrongly-entered score — see SaveReportCard.
            var fullCurriculum = await SubjectCatalog.FullCurriculumForAsync(_db, student);
            // Tick exactly what THIS term's card offers (per-term rows; enrolment
            // default until this term has been saved once).
            var currentlyOffered = await SubjectCatalog.ForStudentAsync(_db, student, selectedTerm);
            var offeredNames = new HashSet<string>(
                currentlyOffered.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);

            var results = await _db.Results
                .Where(r => r.StudentId == studentId && r.Term == selectedTerm && r.Session == selectedSession)
                .ToListAsync();

            var scoredNames = new HashSet<string>(results.Select(r => r.Subject), StringComparer.OrdinalIgnoreCase);

            // Keep any SCORED subject that isn't in the curriculum file on the card too
            // (historical scores must stay visible). Enrolments alone do NOT add rows:
            // the curriculum file is the picker's full list, so retired subjects
            // (e.g. the old combined "Nigerian Language") fall away when unticked.
            var pickerSubjects = fullCurriculum
                .Concat(currentlyOffered.Where(s => scoredNames.Contains(s.Name)
                    && !fullCurriculum.Any(f => string.Equals(f.Name, s.Name, StringComparison.OrdinalIgnoreCase))))
                .ToList();

            var card = await _db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == studentId && c.Term == selectedTerm && c.Session == selectedSession);

            var rows = ReportCardBuilder.BuildSubjects(pickerSubjects, results, selectedTerm, selectedSession);
            foreach (var row in rows)
                row.IsOffered = offeredNames.Contains(row.Subject);

            ViewBag.FullSubjectCount = pickerSubjects.Count;
            ViewBag.OfferedCount = rows.Count(r => r.IsOffered);

            // For SS students, group the picker by arm so the teacher sees exactly
            // what Science/Arts/Commercial each offer. Groups are pre-ticked from
            // the student's own arm (see the ticking above).
            ViewBag.IsSeniorSecondary = SchoolClasses.IsSeniorSecondary(student.ClassName);
            ViewBag.StudentArm = student.Arm;
            ViewBag.SubjectGroup = new Func<string, string>(name => SeniorSecondarySubjects.GroupOf(name));

            ViewBag.Teacher = teacher;
            ViewBag.Student = student;
            ViewBag.Term    = selectedTerm;
            ViewBag.Session = selectedSession;
            ViewBag.Terms   = Terms.All;
            ViewBag.Card    = card;
            return View(rows);
        }

        /// <summary>
        /// Saves subject scores (CA out of 30, Exam out of 70) and the behaviour/attendance
        /// assessment. Blank subject rows are skipped. Automatic remarks are filled in when the
        /// teacher leaves them blank.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveReportCard(
            int studentId, string term, string session,
            int daysSchoolOpened, int daysPresent,
            int punctuality, int neatness, int politeness, int honesty, int cooperation, int leadership,
            int handwriting, int verbalFluency, int sports, int creativity, int handlingTools,
            string? teacherRemark, string? proprietorRemark,
            IFormCollection form)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            var student   = await _db.Students.FindAsync(studentId);

            if (student == null || teacher == null || !myClasses.Contains(student.ClassName))
            { TempData["Error"] = "That student is not in one of your classes."; return RedirectToAction("ReportCards"); }

            if (!Terms.All.Contains(term))
            { TempData["Error"] = "Invalid term."; return RedirectToAction("EnterReportCard", new { studentId }); }

            // Days present can never exceed days opened — otherwise the printed card
            // shows negative days absent. (Only checked when no register exists;
            // with a register the figures come from the daily rows instead.)
            var hasRegister = await _db.Attendances.AnyAsync(a =>
                a.StudentId == studentId && a.Term == term && a.Session == session);
            if (!hasRegister && daysPresent > daysSchoolOpened)
            { TempData["Error"] = "Days present cannot be more than days the school opened."; return RedirectToAction("EnterReportCard", new { studentId, term, session }); }

            // Locked-sheet guard: once the teacher (or proprietor) has signed, or the
            // card is published, nothing on the sheet may change. This is what makes
            // the signatures meaningful — a signed sheet is the sheet that was checked.
            var existingCard = await _db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == studentId && c.Term == term && c.Session == session);
            if (existingCard != null && existingCard.IsLocked)
            {
                TempData["Error"] = existingCard.IsPublished
                    ? "This report card is published and locked. Unpublishing alone does not unlock it — the proprietor must reopen it (Proprietor → Report Cards) before it can be corrected."
                    : "This report card has been signed and is locked. It can no longer be edited — ask the proprietor to reopen it (Proprietor → Report Cards) if something needs correcting.";
                return RedirectToAction("EnterReportCard", new { studentId, term, session });
            }

            var user = await _userManager.GetUserAsync(User);

            // The teacher picks, from the full class curriculum, the subjects this
            // student is offering on this card. Tick = offered. Unticking a subject
            // removes it from the card — and any score entered for it this term is
            // deleted below — so a wrongly-scored subject can be fixed (this replaces
            // the old rule that force-kept every previously scored subject offered).
            var picked = form["offeredSubjects"].ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var effectiveOffered = picked.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var fullCurriculum = await SubjectCatalog.FullCurriculumForAsync(_db, student);
            var offered = fullCurriculum
                .Where(s => effectiveOffered.Any(n => string.Equals(n, s.Name, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            // Persist the choice (inactive rows keep their history), unless the sheet
            // is locked — locked sheets were already rejected above.
            await SubjectCatalog.SetOfferedSubjectsAsync(_db, studentId, student.ClassName, term, effectiveOffered);

            // Unticked subjects are not posted back with score fields, so their rows
            // never reach the loop below. Remove any score stored this term for a
            // subject the teacher unticked, so it stops counting in every total.
            var untickedScores = await _db.Results
                .Where(r => r.StudentId == studentId && r.Term == term && r.Session == session
                            && !effectiveOffered.Contains(r.Subject))
                .ToListAsync();
            // Contains() above is case-sensitive at the SQL level?guarded by the
            // loop below for any case-variant the query might have missed.
            foreach (var stray in untickedScores)
            {
                if (!effectiveOffered.Any(n => string.Equals(n, stray.Subject, StringComparison.OrdinalIgnoreCase)))
                    _db.Results.Remove(stray);
            }

            foreach (var subject in offered)
            {
                var caRaw   = form[$"ca_{subject.Name}"].ToString();
                var examRaw = form[$"exam_{subject.Name}"].ToString();

                // Blank row = no score for this subject this term. If a score was
                // entered before by mistake, blanking the row and saving removes it,
                // so it stops counting in the average and disappears from the card.
                if (string.IsNullOrWhiteSpace(caRaw) && string.IsNullOrWhiteSpace(examRaw))
                {
                    var stray = await _db.Results.FirstOrDefaultAsync(r =>
                        r.StudentId == studentId && r.Subject == subject.Name && r.Term == term && r.Session == session);
                    if (stray != null) _db.Results.Remove(stray);
                    continue;
                }

                if (!decimal.TryParse(caRaw,   out var ca))   ca   = 0;
                if (!decimal.TryParse(examRaw, out var exam)) exam = 0;

                ca   = Math.Clamp(ca,   0, 30);
                exam = Math.Clamp(exam, 0, 70);

                var total  = ca + exam;
                var grade  = Grades.Letter(total);
                var remark = Grades.SubjectRemark(total);

                // The student's offer row is what ties a score to a subject they take.
                var enrolment = await _db.StudentSubjects
                    .FirstOrDefaultAsync(ss => ss.StudentId == studentId && ss.SubjectId == subject.Id);

                if (enrolment == null && subject.Id != 0)
                {
                    enrolment = new StudentSubject { StudentId = studentId, SubjectId = subject.Id, IsActive = true };
                    _db.StudentSubjects.Add(enrolment);
                    await _db.SaveChangesAsync();
                }

                var existing = await _db.Results.FirstOrDefaultAsync(r =>
                    r.StudentId == studentId && r.Subject == subject.Name && r.Term == term && r.Session == session);

                if (existing != null)
                {
                    existing.CA = ca; existing.Exam = exam;
                    existing.Total = total; existing.Grade = grade; existing.Remark = remark;
                    existing.StudentSubjectId = enrolment?.Id ?? existing.StudentSubjectId;
                    existing.EnteredBy = user?.FullName ?? existing.EnteredBy;
                }
                else
                {
                    _db.Results.Add(new Result
                    {
                        StudentId        = studentId,
                        StudentSubjectId = enrolment?.Id,
                        Subject          = subject.Name,
                        ClassName        = student.ClassName,
                        Term             = term,
                        Session          = session,
                        CA               = ca,
                        Exam             = exam,
                        Total            = total,
                        Grade            = grade,
                        Remark           = remark,
                        EnteredBy        = user?.FullName ?? ""
                    });
                }
            }

            var card = await _db.ReportCards.FirstOrDefaultAsync(c =>
                c.StudentId == studentId && c.Term == term && c.Session == session);

            if (card == null)
            {
                card = new ReportCard { StudentId = studentId, Term = term, Session = session };
                _db.ReportCards.Add(card);
            }

            card.ClassName = student.ClassName;

            card.Punctuality   = Math.Clamp(punctuality, 1, 5);
            card.Neatness      = Math.Clamp(neatness, 1, 5);
            card.Politeness    = Math.Clamp(politeness, 1, 5);
            card.Honesty       = Math.Clamp(honesty, 1, 5);
            card.Cooperation   = Math.Clamp(cooperation, 1, 5);
            card.Leadership    = Math.Clamp(leadership, 1, 5);
            card.Handwriting   = Math.Clamp(handwriting, 1, 5);
            card.VerbalFluency = Math.Clamp(verbalFluency, 1, 5);
            card.Sports        = Math.Clamp(sports, 1, 5);
            card.Creativity    = Math.Clamp(creativity, 1, 5);
            card.HandlingTools = Math.Clamp(handlingTools, 1, 5);
            card.EnteredBy     = user?.FullName ?? "";
            card.UpdatedAt     = DateTime.UtcNow;

            // Attendance on the sheet comes from the daily records when they exist, so the
            // teacher cannot accidentally type figures that disagree with the register.
            var markedDays = await _db.Attendances.CountAsync(a =>
                a.StudentId == studentId && a.Term == term && a.Session == session);

            if (markedDays > 0)
            {
                var summary = await AttendanceService.SummariseAsync(_db, studentId, term, session);
                card.DaysSchoolOpened = summary.DaysOpened;
                card.DaysPresent      = summary.DaysPresent;
                card.DaysLate         = summary.DaysLate;
            }
            else
            {
                // No register for this term yet — fall back to what the teacher typed.
                // Present is clamped to opened so the card can never show negative absent days.
                card.DaysSchoolOpened = Math.Max(0, daysSchoolOpened);
                card.DaysPresent      = Math.Clamp(daysPresent, 0, card.DaysSchoolOpened);
                card.DaysLate         = 0;
            }

            // Automatic remarks from this term's average; typed text wins.
            var termResults = await _db.Results
                .Where(r => r.StudentId == studentId && r.Term == term && r.Session == session)
                .ToListAsync();

            // Include rows added in this request that EF has not counted yet.
            var pending = _db.ChangeTracker.Entries<Result>()
                .Where(e => e.State == EntityState.Added &&
                            e.Entity.StudentId == studentId && e.Entity.Term == term && e.Entity.Session == session)
                .Select(e => e.Entity).ToList();
            termResults.AddRange(pending);

            // Exclude rows deleted in this save (blanked or unticked wrong subjects),
            // so the average — and both remarks — reflect only what remains.
            var deletedIds = _db.ChangeTracker.Entries<Result>()
                .Where(e => e.State == EntityState.Deleted &&
                            e.Entity.StudentId == studentId && e.Entity.Term == term && e.Entity.Session == session)
                .Select(e => e.Entity.Id).ToHashSet();
            if (deletedIds.Count > 0)
                termResults.RemoveAll(r => deletedIds.Contains(r.Id));

            var average = termResults.Count == 0
                ? 0
                : Math.Round(termResults.Sum(r => r.Total) / termResults.Count, 2);

            // Remarks: freshly typed words win; a previously typed custom remark is
            // kept; otherwise the automatic remark for the CURRENT average is stored,
            // so re-saving after a score change always refreshes an automatic remark.
            // The proprietor's remark belongs to the proprietor — the teacher may only
            // set it while the card is still an unsigned draft; once countersigned,
            // the stored remark is preserved verbatim.
            card.TeacherRemark = Grades.ResolveTeacherRemark(
                teacherRemark, card.TeacherRemark, average, student.FirstName);

            card.ProprietorRemark = Grades.ResolveProprietorRemark(
                proprietorRemark, card.ProprietorRemark, average,
                preserveStored: card.IsProprietorSigned);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Report card saved for {student.FirstName} {student.LastName} ({term}).";
            return RedirectToAction("EnterReportCard", new { studentId, term, session });
        }

        /// <summary>
        /// The teacher signs the sheet. Signing is what lets the card be published, so a sheet
        /// with no teacher signature can never reach a student. Only this class's teacher may
        /// sign, and only while the card is unpublished.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> SignReportCard(int id)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            var card      = await _db.ReportCards.FirstOrDefaultAsync(c => c.Id == id);

            if (card == null || !myClasses.Contains(card.ClassName))
            { TempData["Error"] = "That report card is not in one of your classes."; return RedirectToAction("ReportCards"); }

            if (card.IsPublished)
            { TempData["Error"] = "This card is published and locked. Unpublishing alone does not unlock it — ask the Proprietor to reopen it (Proprietor → Report Cards) before changing anything."; return RedirectToAction("EnterReportCard", new { studentId = card.StudentId, term = card.Term, session = card.Session }); }

            // An empty sheet (no scores at all this term) must never be signed: there
            // is nothing attested, and it would publish as a blank report card.
            var hasScores = await _db.Results.AnyAsync(r =>
                r.StudentId == card.StudentId && r.Term == card.Term && r.Session == card.Session);
            if (!hasScores)
            { TempData["Error"] = "Enter at least one score before signing this sheet — an empty report card cannot be signed."; return RedirectToAction("EnterReportCard", new { studentId = card.StudentId, term = card.Term, session = card.Session }); }

            var me = await _userManager.GetUserAsync(User);
            card.TeacherSignature = string.IsNullOrWhiteSpace(me?.FullName) ? "Class Teacher" : me!.FullName;
            card.TeacherSignedAt  = DateTime.UtcNow;
            card.UpdatedAt        = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Report card signed. You can publish it now.";
            return RedirectToAction("EnterReportCard", new { studentId = card.StudentId, term = card.Term, session = card.Session });
        }

        /// <summary>
        /// Publish / unpublish a card. Publishing requires the teacher's signature and the
        /// proprietor's countersignature, which is what the school asks for on every sheet.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            var card      = await _db.ReportCards.Include(c => c.Student).FirstOrDefaultAsync(c => c.Id == id);
            if (card == null || !myClasses.Contains(card.ClassName)) return NotFound();

            if (!card.IsPublished && (!card.IsTeacherSigned || !card.IsProprietorSigned))
            {
                TempData["Error"] = !card.IsTeacherSigned
                    ? "Sign the report card before publishing it."
                    : "The proprietor must countersign the report card before it can be published.";
                return RedirectToAction("EnterReportCard", new { studentId = card.StudentId, term = card.Term, session = card.Session });
            }

            card.IsPublished = !card.IsPublished;
            card.UpdatedAt   = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Success"] = card.IsPublished
                ? "Report card published. The student can now see it."
                : "Report card unpublished.";

            return RedirectToAction("EnterReportCard", new
            { studentId = card.StudentId, term = card.Term, session = card.Session });
        }

        /// <summary>The printable report card, built from saved scores.</summary>
        public async Task<IActionResult> ViewReportCard(int studentId, string? term, string? session)
        {
            var teacher   = await GetTeacherAsync();
            var myClasses = await GetMyClassesAsync(teacher);
            var student   = await _db.Students.FindAsync(studentId);
            if (student == null || teacher == null || !myClasses.Contains(student.ClassName))
            { TempData["Error"] = "That student is not in one of your classes."; return RedirectToAction("ReportCards"); }

            var selectedTerm    = Terms.All.Contains(term ?? "") ? term! : Terms.First;
            var selectedSession = string.IsNullOrWhiteSpace(session) ? CurrentSession() : session;

            var card = await ReportCardAssembler.BuildAsync(_db, student, selectedTerm, selectedSession);
            return View("~/Views/ReportCard/Print.cshtml", card);
        }
    }
}
