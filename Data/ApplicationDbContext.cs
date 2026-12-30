using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using DeFirdausPortal.Models;

namespace DeFirdausPortal.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Student>               Students              { get; set; }
        public DbSet<Teacher>               Teachers              { get; set; }
        public DbSet<Salary>                Salaries              { get; set; }
        public DbSet<Payment>               Payments              { get; set; }
        public DbSet<InstalmentPayment>     Instalments           { get; set; }
        public DbSet<Expense>               Expenses              { get; set; }
        public DbSet<AttendanceRecord>      Attendances           { get; set; }
        public DbSet<Subject>               Subjects              { get; set; }
        public DbSet<StudentSubject>        StudentSubjects       { get; set; }
        public DbSet<Result>                Results               { get; set; }
        public DbSet<ReportCard>            ReportCards           { get; set; }
        public DbSet<TeacherClass>          TeacherClasses        { get; set; }
        public DbSet<AdmissionApplication>  AdmissionApplications { get; set; }
        public DbSet<Notice>                Notices               { get; set; }
        public DbSet<LoginAudit>            LoginAudits           { get; set; }
        public DbSet<NavigationAudit>       NavigationAudits      { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                .HasOne(u => u.StudentProfile)
                .WithOne(s => s.User)
                .HasForeignKey<Student>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ApplicationUser>()
                .HasOne(u => u.TeacherProfile)
                .WithOne(t => t.User)
                .HasForeignKey<Teacher>(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Teacher>()
                .HasMany(t => t.Salaries)
                .WithOne(s => s.Teacher)
                .HasForeignKey(s => s.TeacherId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Student>()
                .HasMany(s => s.Payments)
                .WithOne(p => p.Student)
                .HasForeignKey(p => p.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Student>()
                .HasMany(s => s.Attendances)
                .WithOne(a => a.Student)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Student>()
                .HasMany(s => s.Results)
                .WithOne(r => r.Student)
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Student>()
                .HasMany(s => s.ReportCards)
                .WithOne(r => r.Student)
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Teacher>()
                .HasMany(t => t.Classes)
                .WithOne(c => c.Teacher)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TeacherClass>()
                .HasIndex(c => new { c.TeacherId, c.ClassName })
                .IsUnique();

            builder.Entity<Payment>()
                .HasMany(p => p.Instalments)
                .WithOne(i => i.Payment)
                .HasForeignKey(i => i.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Decimal precision
            foreach (var prop in new[] { "BasicSalary","Allowances","Deductions","NetSalary" })
                builder.Entity<Salary>().Property(prop).HasPrecision(18, 2);
            foreach (var prop in new[] { "TotalAmount","AmountPaid","Balance" })
                builder.Entity<Payment>().Property(prop).HasPrecision(18, 2);
            builder.Entity<InstalmentPayment>().Property(i => i.Amount).HasPrecision(18, 2);
            builder.Entity<Expense>().Property(e => e.Amount).HasPrecision(18, 2);
            builder.Entity<AdmissionApplication>().Property(a => a.FormFee).HasPrecision(18, 2);
            foreach (var prop in new[] { "CA","Exam","Total" })
                builder.Entity<Result>().Property(prop).HasPrecision(5, 2);

            builder.Entity<Student>().HasIndex(s => s.AdmissionNo).IsUnique();
            builder.Entity<Teacher>().HasIndex(t => t.StaffNo).IsUnique();
            builder.Entity<AdmissionApplication>().HasIndex(a => a.ApplicationNo).IsUnique();

            // One report card per student per term per session.
            builder.Entity<ReportCard>()
                .HasIndex(r => new { r.StudentId, r.Term, r.Session })
                .IsUnique();

            // ---- Subjects: one row per (class, subject) ------------------------
            builder.Entity<Subject>()
                .HasIndex(s => new { s.ClassName, s.Name })
                .IsUnique();

            // ---- Which subjects each student offers --------------------------
            // One offer row per (student, subject, term): the "" default row plus one
            // row per term that has been saved separately.
            builder.Entity<StudentSubject>()
                .HasIndex(ss => new { ss.StudentId, ss.SubjectId, ss.Term })
                .IsUnique();

            builder.Entity<StudentSubject>()
                .HasOne(ss => ss.Student)
                .WithMany(s => s.Subjects)
                .HasForeignKey(ss => ss.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StudentSubject>()
                .HasOne(ss => ss.Subject)
                .WithMany()
                .HasForeignKey(ss => ss.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // A score belongs to a subject the student offers.
            builder.Entity<Result>()
                .HasOne(r => r.StudentSubject)
                .WithMany()
                .HasForeignKey(r => r.StudentSubjectId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Result>()
                .HasIndex(r => new { r.StudentId, r.Subject, r.Term, r.Session })
                .IsUnique();

            // ---- Query indexes --------------------------------------------------
            // These tables are filtered and sorted on almost every portal page, so index the
            // columns the queries actually use rather than leaning on full scans.
            builder.Entity<AttendanceRecord>()
                .HasIndex(a => new { a.StudentId, a.Term, a.Session });

            builder.Entity<AttendanceRecord>()
                .HasIndex(a => new { a.ClassName, a.Date });

            builder.Entity<AttendanceRecord>()
                .HasIndex(a => a.WeekStart);

            builder.Entity<LoginAudit>().HasIndex(l => l.Timestamp);
            builder.Entity<NavigationAudit>().HasIndex(n => n.Timestamp);
            builder.Entity<ReportCard>().HasIndex(c => new { c.ClassName, c.IsPublished });
            builder.Entity<Student>().HasIndex(s => new { s.ClassName, s.IsActive });
        }
    }
}
