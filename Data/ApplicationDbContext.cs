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
        public DbSet<Result>                Results               { get; set; }
        public DbSet<CbtQuestion>           CbtQuestions          { get; set; }
        public DbSet<CbtExamSession>        CbtExamSessions       { get; set; }
        public DbSet<CbtResult>             CbtResults            { get; set; }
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
                .HasMany(s => s.CbtResults)
                .WithOne(r => r.Student)
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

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
            foreach (var prop in new[] { "CA1","CA2","Exam","Total" })
                builder.Entity<Result>().Property(prop).HasPrecision(5, 2);

            builder.Entity<Student>().HasIndex(s => s.AdmissionNo).IsUnique();
            builder.Entity<Teacher>().HasIndex(t => t.StaffNo).IsUnique();
            builder.Entity<AdmissionApplication>().HasIndex(a => a.ApplicationNo).IsUnique();
        }
    }
}
