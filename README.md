# De-Firdaus Educational School Portal

A comprehensive school management system built with ASP.NET Core 8, MySQL, and HTML/CSS. Complete with authentication, role-based access, admissions, attendance, results, CBT exams, and financial management.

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
7. **Open browser:** https://localhost:5001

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

## Features

✅ **Authentication** — Secure login with role-based routing
✅ **User Management** — Create, activate/deactivate accounts
✅ **Student Management** — Enroll, track records
✅ **Attendance** — Teachers mark daily (Present/Absent/Late)
✅ **Results** — Primary (manual entry), Secondary (CBT auto-scored)
✅ **CBT Exams** — Computer-based testing for secondary students
✅ **Admissions** — Online application form with payment
✅ **Payments** — Paystack, Flutterwave, Opay, Bank Transfer, instalments
✅ **Salary** — Track staff salary payments
✅ **Expenses** — Record school spending
✅ **Reports** — Financial, attendance, student reports
✅ **Audit Trail** — Login & navigation logs
✅ **Exception Handling** — Comprehensive error handling throughout

## Project Structure

```
Models/           ← Domain models (Student, Payment, etc.)
Controllers/      ← Business logic (Admin, Secretary, Teacher, etc.)
Views/            ← HTML/Razor views with CSS
Data/             ← Database context & migrations
Middleware/       ← Navigation audit logging
wwwroot/          ← Static files (CSS, JS, images, uploads)
appsettings.json  ← Configuration & school settings
Program.cs        ← App startup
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

**"Port 5001 already in use"**
→ Run: `dotnet run --urls "https://localhost:5002"`

## Key Modules

### Admin Dashboard
- User management (create accounts, reset passwords)
- CBT exam approval & sessions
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
- Mark daily attendance
- Enter student results (Primary only)
- Create CBT questions (secondary)
- View class performance

### Student Dashboard
- View own results & attendance
- Take CBT exams (secondary)
- View fee payments
- Access past questions (during revision period)

### Proprietor Dashboard
- Read-only access to all dashboards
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
