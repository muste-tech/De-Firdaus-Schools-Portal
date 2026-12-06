using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Models
{
    public static class Roles
    {
        public const string Admin      = "Admin";
        public const string Proprietor = "Proprietor";
        public const string Secretary  = "Secretary";
        public const string Teacher    = "Teacher";
        public const string Student    = "Student";
    }

    public static class SchoolClasses
    {
        public static readonly string[] Primary   = { "Basic 1", "Basic 2", "Basic 3", "Basic 4", "Basic 5", "Basic 6" };
        public static readonly string[] Secondary = { "JSS 1", "JSS 2", "JSS 3", "SS 1", "SS 2", "SS 3" };
        public static readonly string[] All       = { "Basic 1","Basic 2","Basic 3","Basic 4","Basic 5","Basic 6","JSS 1","JSS 2","JSS 3","SS 1","SS 2","SS 3" };
        public static bool IsSecondary(string cls) => Secondary.Contains(cls);
    }

    public static class Terms
    {
        public const string First  = "1st Term";
        public const string Second = "2nd Term";
        public const string Third  = "3rd Term";
        public static readonly string[] All = { First, Second, Third };
    }

    public class ApplicationUser : IdentityUser
    {
        public string  FullName    { get; set; } = string.Empty;
        public string  Role        { get; set; } = string.Empty;
        public bool    IsActive    { get; set; } = true;
        public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
        public string? ProfilePhoto { get; set; }
        public Student?  StudentProfile { get; set; }
        public Teacher?  TeacherProfile { get; set; }
    }

    public class Student
    {
        public int      Id          { get; set; }
        public string   UserId      { get; set; } = string.Empty;
        public string   AdmissionNo { get; set; } = string.Empty;
        public string   FirstName   { get; set; } = string.Empty;
        public string   LastName    { get; set; } = string.Empty;
        public string   MiddleName  { get; set; } = string.Empty;
        public string   Gender      { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string   Address     { get; set; } = string.Empty;
        public string   PhoneNumber { get; set; } = string.Empty;
        public string   ParentName  { get; set; } = string.Empty;
        public string   ParentPhone { get; set; } = string.Empty;
        public string   ClassName   { get; set; } = string.Empty;
        public string   Section     { get; set; } = "A";
        public string   Session     { get; set; } = string.Empty;
        public string   Religion    { get; set; } = string.Empty;
        public bool     IsActive    { get; set; } = true;
        public DateTime EnrolledAt  { get; set; } = DateTime.UtcNow;
        public string?  PhotoPath   { get; set; }
        public ApplicationUser?              User        { get; set; }
        public ICollection<Payment>          Payments    { get; set; } = new List<Payment>();
        public ICollection<AttendanceRecord> Attendances { get; set; } = new List<AttendanceRecord>();
        public ICollection<Result>           Results     { get; set; } = new List<Result>();
        public ICollection<CbtResult>        CbtResults  { get; set; } = new List<CbtResult>();
    }

    public class Teacher
    {
        public int      Id             { get; set; }
        public string   UserId         { get; set; } = string.Empty;
        public string   StaffNo        { get; set; } = string.Empty;
        public string   FirstName      { get; set; } = string.Empty;
        public string   LastName       { get; set; } = string.Empty;
        public string   MiddleName     { get; set; } = string.Empty;
        public string   Gender         { get; set; } = string.Empty;
        public string   Department     { get; set; } = string.Empty;
        public string   Designation    { get; set; } = string.Empty;
        public string   PhoneNumber    { get; set; } = string.Empty;
        public string   Address        { get; set; } = string.Empty;
        public DateTime DateJoined     { get; set; }
        public bool     IsActive       { get; set; } = true;
        public string?  AssignedClass  { get; set; }
        public string?  Subjects       { get; set; }
        public ApplicationUser?    User     { get; set; }
        public ICollection<Salary> Salaries { get; set; } = new List<Salary>();
    }

    public class Salary
    {
        public int      Id            { get; set; }
        public int      TeacherId     { get; set; }
        public decimal  BasicSalary   { get; set; }
        public decimal  Allowances    { get; set; }
        public decimal  Deductions    { get; set; }
        public decimal  NetSalary     { get; set; }
        public string   Month         { get; set; } = string.Empty;
        public string   PaymentStatus { get; set; } = "Pending";
        public DateTime? PaidOn       { get; set; }
        public string   Remarks       { get; set; } = string.Empty;
        public DateTime CreatedAt     { get; set; } = DateTime.UtcNow;
        public string   RecordedBy    { get; set; } = string.Empty;
        public Teacher? Teacher       { get; set; }
    }

    public class Payment
    {
        public int      Id             { get; set; }
        public int      StudentId      { get; set; }
        public string   PaymentType    { get; set; } = string.Empty;
        public decimal  TotalAmount    { get; set; }
        public decimal  AmountPaid     { get; set; }
        public decimal  Balance        { get; set; }
        public bool     IsInstalment   { get; set; }
        public string   PaymentMethod  { get; set; } = string.Empty;
        public string   ReceiptNo      { get; set; } = string.Empty;
        public string   Term           { get; set; } = string.Empty;
        public string   Session        { get; set; } = string.Empty;
        public string   Status         { get; set; } = "Pending";
        public DateTime PaidOn         { get; set; } = DateTime.UtcNow;
        public string   RecordedBy     { get; set; } = string.Empty;
        public string   Remarks        { get; set; } = string.Empty;
        public string?  ProofOfPayment { get; set; }
        public string?  TransactionRef { get; set; }
        public Student? Student        { get; set; }
        public ICollection<InstalmentPayment> Instalments { get; set; } = new List<InstalmentPayment>();
    }

    public class InstalmentPayment
    {
        public int      Id             { get; set; }
        public int      PaymentId      { get; set; }
        public decimal  Amount         { get; set; }
        public DateTime PaidOn         { get; set; } = DateTime.UtcNow;
        public string   Method         { get; set; } = string.Empty;
        public string   RecordedBy     { get; set; } = string.Empty;
        public string?  TransactionRef { get; set; }
        public Payment? Payment        { get; set; }
    }

    public class Expense
    {
        public int      Id          { get; set; }
        public string   Title       { get; set; } = string.Empty;
        public string   Category    { get; set; } = string.Empty;
        public decimal  Amount      { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string   PaidTo      { get; set; } = string.Empty;
        public string   ApprovedBy  { get; set; } = string.Empty;
        public string   Remarks     { get; set; } = string.Empty;
        public string   RecordedBy  { get; set; } = string.Empty;
        public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
    }

    public class AttendanceRecord
    {
        public int      Id        { get; set; }
        public int      StudentId { get; set; }
        public string   ClassName { get; set; } = string.Empty;
        public DateTime Date      { get; set; }
        public string   Status    { get; set; } = string.Empty;
        public string   MarkedBy  { get; set; } = string.Empty;
        public string   Term      { get; set; } = string.Empty;
        public string   Session   { get; set; } = string.Empty;
        public Student? Student   { get; set; }
    }

    public class Subject
    {
        public int    Id             { get; set; }
        public string Name           { get; set; } = string.Empty;
        public string ClassName      { get; set; } = string.Empty;
        public string TeacherUserId  { get; set; } = string.Empty;
        public bool   IsActive       { get; set; } = true;
    }

    public class Result
    {
        public int      Id        { get; set; }
        public int      StudentId { get; set; }
        public string   Subject   { get; set; } = string.Empty;
        public string   ClassName { get; set; } = string.Empty;
        public string   Term      { get; set; } = string.Empty;
        public string   Session   { get; set; } = string.Empty;
        public decimal  CA1       { get; set; }
        public decimal  CA2       { get; set; }
        public decimal  Exam      { get; set; }
        public decimal  Total     { get; set; }
        public string   Grade     { get; set; } = string.Empty;
        public string   Remark    { get; set; } = string.Empty;
        public string   EnteredBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Student? Student   { get; set; }
    }

    public class CbtQuestion
    {
        public int      Id             { get; set; }
        public string   Subject        { get; set; } = string.Empty;
        public string   ClassName      { get; set; } = string.Empty;
        public string   Term           { get; set; } = string.Empty;
        public string   Session        { get; set; } = string.Empty;
        public string   QuestionText   { get; set; } = string.Empty;
        public string   OptionA        { get; set; } = string.Empty;
        public string   OptionB        { get; set; } = string.Empty;
        public string   OptionC        { get; set; } = string.Empty;
        public string   OptionD        { get; set; } = string.Empty;
        public string   CorrectAnswer  { get; set; } = string.Empty;
        public string   CreatedBy      { get; set; } = string.Empty;
        public bool     IsApproved     { get; set; } = false;
        public bool     IsPastQuestion { get; set; } = false;
        public DateTime CreatedAt      { get; set; } = DateTime.UtcNow;
    }

    public class CbtExamSession
    {
        public int      Id               { get; set; }
        public string   Subject          { get; set; } = string.Empty;
        public string   ClassName        { get; set; } = string.Empty;
        public string   Term             { get; set; } = string.Empty;
        public string   Session          { get; set; } = string.Empty;
        public DateTime StartTime        { get; set; }
        public DateTime EndTime          { get; set; }
        public int      DurationMins     { get; set; }
        public bool     IsActive         { get; set; } = false;
        public bool     IsRevisionPeriod { get; set; } = false;
        public string   CreatedBy        { get; set; } = string.Empty;
    }

    public class CbtResult
    {
        public int      Id             { get; set; }
        public int      StudentId      { get; set; }
        public int      ExamSessionId  { get; set; }
        public string   Subject        { get; set; } = string.Empty;
        public string   ClassName      { get; set; } = string.Empty;
        public string   Term           { get; set; } = string.Empty;
        public string   Session        { get; set; } = string.Empty;
        public int      Score          { get; set; }
        public int      TotalQuestions { get; set; }
        public DateTime SubmittedAt    { get; set; } = DateTime.UtcNow;
        public Student?        Student     { get; set; }
        public CbtExamSession? ExamSession { get; set; }
    }

    public class AdmissionApplication
    {
        public int      Id             { get; set; }
        public string   ApplicationNo  { get; set; } = string.Empty;
        public string   FirstName      { get; set; } = string.Empty;
        public string   LastName       { get; set; } = string.Empty;
        public string   MiddleName     { get; set; } = string.Empty;
        public string   Gender         { get; set; } = string.Empty;
        public DateTime DateOfBirth    { get; set; }
        public string   ClassApplying  { get; set; } = string.Empty;
        public string   ParentName     { get; set; } = string.Empty;
        public string   ParentPhone    { get; set; } = string.Empty;
        public string   ParentEmail    { get; set; } = string.Empty;
        public string   Address        { get; set; } = string.Empty;
        public string   PreviousSchool { get; set; } = string.Empty;
        public string   Religion       { get; set; } = string.Empty;
        public string   PaymentMethod  { get; set; } = string.Empty;
        public string   PaymentStatus  { get; set; } = "Pending";
        public string?  TransactionRef { get; set; }
        public string?  ProofOfPayment { get; set; }
        public decimal  FormFee        { get; set; } = 5000;
        public string   Status         { get; set; } = "Pending";
        public string   Type           { get; set; } = "Full";
        public string   Remarks        { get; set; } = string.Empty;
        public DateTime AppliedAt      { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt    { get; set; }
        public string   ReviewedBy     { get; set; } = string.Empty;
    }

    public class Notice
    {
        public int      Id        { get; set; }
        public string   Title     { get; set; } = string.Empty;
        public string   Content   { get; set; } = string.Empty;
        public string   Target    { get; set; } = "All";
        public bool     IsActive  { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string   CreatedBy { get; set; } = string.Empty;
        public DateTime? ExpiresAt { get; set; }
    }

    public class LoginAudit
    {
        public int      Id        { get; set; }
        public string   UserId    { get; set; } = string.Empty;
        public string   UserName  { get; set; } = string.Empty;
        public string   FullName  { get; set; } = string.Empty;
        public string   Role      { get; set; } = string.Empty;
        public string   Action    { get; set; } = string.Empty;
        public string   IpAddress { get; set; } = string.Empty;
        public string   UserAgent { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class NavigationAudit
    {
        public int      Id         { get; set; }
        public string   UserId     { get; set; } = string.Empty;
        public string   UserName   { get; set; } = string.Empty;
        public string   Role       { get; set; } = string.Empty;
        public string   Controller { get; set; } = string.Empty;
        public string   Action     { get; set; } = string.Empty;
        public string   Url        { get; set; } = string.Empty;
        public string   IpAddress  { get; set; } = string.Empty;
        public DateTime Timestamp  { get; set; } = DateTime.UtcNow;
    }
}
