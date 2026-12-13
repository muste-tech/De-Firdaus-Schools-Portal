# De-Firdaus Educational School Portal

A school management system built with ASP.NET Core 8 and MySQL. Covers authentication, role-based access,
admissions, per-student attendance with weekly views, three-term report cards, results, and financial management.

## Quick Start

### Prerequisites
- .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
- MySQL 8.0+: https://dev.mysql.com/downloads/mysql/
- VS Code with C# Dev Kit extension

### Setup (5 minutes)

1. **Extract project** to a folder
2. **Open in VS Code:** File → Open Folder
3. **Open terminal:** Ctrl + `
4. **Restore packages:**
   ```bash
   dotnet restore
   ```
5. **Check the connection string.** `appsettings.json` intentionally holds a placeholder
   (`Password=__SET_IN_USER_SECRETS__`). The real value lives outside the repo in .NET user-secrets:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=DeFirdausPortalDb;User=root;Password=YOUR_MYSQL_PASSWORD;"
   ```

   The database does **not** need to exist first — the app creates it and applies migrations on startup.
   If the password is not set, the app stops with a clear message rather than failing obscurely.
6. **Run application:**
   ```bash
   dotnet run
   ```
7. **Open browser:** http://localhost:5080

> If you prefer to manage the schema manually, run `dotnet ef database update` before `dotnet run`.
> Set `Database:RunMigrationsOnStartup` to `false` in `appsettings.json` if you want startup to skip it.

For production configuration, secrets, GitHub, and hosting steps, see **[DEPLOYMENT.md](DEPLOYMENT.md)**.

## Default Accounts

Both accounts are created on first run with **generated strong passwords**. The password is written
to the application log exactly once, at the point the account is created:

```
warn: Program[0]
      Created Admin account abiodunayinde026@gmail.com with a generated password: ******** — save it now, then change it after first login.
```

**Email:** `abiodunayinde026@gmail.com` (Admin)
**Email:** `proprietor@defirdausschool.edu.ng` (Proprietor)

To choose your own passwords instead of the generated ones, set `Seed__AdminPassword` and
`Seed__ProprietorPassword` **before** the very first start. To rotate a password at any time:

```bash
dotnet run -- reset-password admin                      # generates a new strong password
dotnet run -- reset-password proprietor MyNewPass1      # sets a specific password
```

## Demo Accounts

With `Demo:Seed` on (the default in Development) sample accounts are created so every page can be
reviewed immediately. **All demo passwords are `demo1234!`**

| Role | Email |
| --- | --- |
| Teacher | `teacher@demo.defirdaus.local` |
| Secretary | `secretary@demo.defirdaus.local` |
| Student | `student@demo.defirdaus.local` |

In Development the sign-in page lists these accounts under **Other accounts to sign in with** — click a
row to fill in its email, password and role.

Demo students (`student2@…` … `student6@…`) are all in JSS 2 with three terms of scores, published
report cards and a full term of attendance. Each student sees only their own record.

Turn sample data off with `Demo:Seed=false`; it only ever runs in Development, and it never resets the
password of a real Admin, Proprietor or Secretary account.

## Features

✅ **Authentication** — Secure login with role-based routing
✅ **User Management** — Create, activate/deactivate accounts; reset teacher/student passwords; assign classes; exactly one Admin, Proprietor and Secretary
✅ **Student Management** — Enrol students; each student is enrolled in their class's subjects
✅ **Attendance** — Daily register per student, stored weekly (`WeekStart`) and summed per term
✅ **Report Cards** — CA (30) + Exam (70) per subject, three terms per session, 3rd term aggregates the session
✅ **Two-Party Signing** — The class teacher signs a report sheet, then the proprietor countersigns; a card cannot be published until both have signed
✅ **Staff Password Reset** — Admin, Proprietor and Secretary can reset teacher and student passwords and assign classes
✅ **Automatic Remarks** — Class position, teacher remark and proprietor remark
✅ **Subjects** — A real `Subjects` table per class, with a `StudentSubjects` list of what each student offers
✅ **Admissions** — Online application form with payment
✅ **Payments** — Recorded by the school office (Paystack/Flutterwave checkout is planned, not live)
✅ **Salary** — Track staff salary payments
✅ **Expenses** — Record school spending
✅ **Reports** — Financial, attendance, student reports
✅ **Audit Trail** — Login & navigation logs

> **Simulated / planned (not live):** online payment checkout (Paystack, Flutterwave), report-sheet
> payment and automated teacher salary payouts. These records are entered manually today.

## Report Card Signing

Publishing a report card is a two-signature workflow, enforced on the server:

1. The class teacher enters the scores and clicks **Sign this sheet**.
2. The Proprietor opens **Report Cards**, reviews the sheet and clicks **Countersign**.
3. The teacher can now **Publish**. Until both signatures are present, the publish button is
   disabled and the server rejects the request.

Each signature stores the signer's name and the date/time, and both are printed at the foot of the
report sheet. Unpublishing a card hides it from the student again.

## Project Structure

```
Models/           ← One file per class; ViewModels/ holds the view models
Controllers/      ← Business logic (Admin, Secretary, Teacher, Student, Users…)
Views/            ← Razor views
Helpers/          ← SubjectCatalog, AttendanceService, ReportCardAssembler, PortalLookup
Curriculum/       ← Subject lists per class
Data/             ← DbContext, migrations, demo seeder
wwwroot/          ← Static files (CSS, JS, images, uploads)
```

## Configuration

Update `/appsettings.json` with your school details when ready:

```json
{
  "SchoolSettings": {
    "SchoolName": "De-Firdaus Educational School",
    "ProprietorName": "Alhaji Abdullahi Musa Al-Firdaus",
    "Address": "12 Al-Firdaus Street, Akure, Ondo State, Nigeria",
    "Phone1": "+234 803 456 7890",
    "Email": "info@defirdausschool.edu.ng",
    "BankName": "First Bank of Nigeria",
    "AccountNumber": "3012345678",
    "AdmissionFormFee": 5000,
    "PrimaryTermFee": 45000,
    "SecondaryTermFee": 65000
  }
}
```

## Troubleshooting

**"Unable to locate Local Database Runtime"**
→ Install MySQL from https://dev.mysql.com/downloads/mysql/

**"Connection timeout"**
→ Check MySQL Server is running (Windows Services)

**"Access denied for user 'root'"**
→ Update password in appsettings.json connection string

**"Port 5080 already in use"**
→ Run: `dotnet run --urls "http://localhost:5081"`

## Key Modules

### Admin Dashboard
- User management (create accounts, reset passwords)
- Assign teachers to classes
- Notice management
- Admission application review
- Full audit trails

### Secretary Dashboard
- Student enrollment & management
- Fee payment recording (with multiple payment methods)
- Salary management
- Expense tracking
- Financial & attendance reports

### Teacher Dashboard
- Mark daily attendance, with per-student weekly and term reports
- Enter report cards: CA (30) and Exam (70) per subject, plus behaviour ratings
- Sign a report sheet as the class teacher
- Publish a card once the proprietor has countersigned it
- See which students have opened each report card
- View class performance and positions

### Student Portal
A read-only portal. Each student signs in and sees only their own record:
- Weekly, monthly and daily attendance views, plus the term totals printed on the report sheet
- Every published report card, past and present — with both signatures shown
- Individual subject results
- Fee payments

### Proprietor Dashboard
- Read-only access to all dashboards
- Review report cards awaiting the proprietor's countersignature
- View financial reports
- Monitor student/staff statistics
- Review admissions

## Exception Handling

All controllers include comprehensive try-catch blocks:
- Database errors → User-friendly error messages
- Validation errors → Field-level feedback
- Authorization failures → Access denied page
- Unexpected errors → Error page with logging

## Security

- CSRF tokens on all forms
- Role-based authorization on all actions
- Password hashing via ASP.NET Core Identity
- Session timeout after 30 minutes of inactivity
- Account lockout after 5 failed login attempts
- All user actions logged (audit trails)

## Deployment

When ready to deploy, see **[DEPLOYMENT.md](DEPLOYMENT.md)**. At a minimum:

1. Change the default passwords below — they are published in this file.
2. Move the MySQL connection string into an environment variable.
3. Set `AllowedHosts` to your domain.
4. Persist `wwwroot/uploads/` if you run in a container.
5. Configure payment gateway API keys (currently payments are recorded manually, no live checkout).
6. Deploy with the included `Dockerfile`, or to Azure/AWS/DigitalOcean/VPS.

## Support

- .NET Documentation: https://learn.microsoft.com/dotnet/
- ASP.NET Core: https://learn.microsoft.com/aspnet/core/
- Entity Framework: https://learn.microsoft.com/ef/core/
- MySQL: https://dev.mysql.com/doc/

---

**Version:** 1.0
**Status:** Production Ready
**Last Updated:** January 2025

De-Firdaus Educational School Portal © 2025
