# 🎓 De-Firdaus Schools Portal

A clean, modern school portal for **De-Firdaus Schools** — built with ASP.NET Core 8 and MySQL.
It focuses on the two things a school does every day: **attendance** and **report cards**.

> *Diligence · Discipline · Determination* — 43 Fatokun Estate, Apata, Ibadan

![.NET 8](https://img.shields.io/badge/.NET-8.0-blue) ![MySQL](https://img.shields.io/badge/MySQL-8.0+-orange) ![License](https://img.shields.io/badge/license-MIT-green)

---

## ✨ What it does

| Area | Highlights |
|---|---|
| 📅 **Attendance** | Daily class register, weekly summary, and full term reports — for the whole class or a single student |
| 📊 **Report cards** | CA (30) + Exam (70) per subject, three terms per session, automatic totals, averages, class positions and remarks |
| ✍️ **Two-signature publishing** | The class teacher signs, the proprietor countersigns — only then can a card be published to the student |
| 📚 **Full Nigerian curriculum** | Basic 1–6, JSS 1–3 and SS 1–3 (Science / Arts / Commercial arms), with Yoruba, Hausa and Igbo as separate choices and CRS/IRS kept separate |
| 👥 **Role-based access** | Admin, Proprietor, Secretary, Teacher and Student each see only what they should |
| 🎨 **White & wine design** | A single, calm design system — no clutter, works on phones and desktops |

The teacher chooses, from the full class curriculum, exactly which subjects each student offers.
The finished report card prints **only those subjects** — nothing more, nothing less.

---

## 🚀 Quick start

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and
[MySQL 8.0+](https://dev.mysql.com/downloads/mysql/). VS Code with the C# Dev Kit extension is recommended.

```bash
git clone https://github.com/muste-tech/De-Firdaus-Schools-Portal.git
cd De-Firdaus-Schools-Portal
dotnet restore
```

**1. Give the app your database password** (kept outside the repo, in .NET user-secrets):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=DeFirdausPortalDb;User=root;Password=YOUR_MYSQL_PASSWORD;"
```

The database does not need to exist first — the app creates it and applies migrations on startup.
If the password is missing, the app stops with a clear message instead of failing obscurely.

**2. Run it:**

```bash
dotnet run
```

**3. Open your browser:** http://localhost:5080

> Prefer URL 5000? Run `dotnet run --urls "http://127.0.0.1:5000"`.
> Want to manage the schema yourself? Run `dotnet ef database update` first, and set
> `Database:RunMigrationsOnStartup` to `false` in `appsettings.json`.

---

## 🔑 Accounts

### Administration accounts (created on first run)

On the very first start the app creates the **Admin** and **Proprietor** accounts with generated
strong passwords. Each password is printed to the application log **exactly once**:

```
warn: Program[0]
      Created Admin account abiodunayinde026@gmail.com with a generated password: ******** — save it now, then change it after first login.
```

| Role | Email |
|---|---|
| Admin | `abiodunayinde026@gmail.com` |
| Proprietor | `proprietor@defirdausschool.edu.ng` |

Want your own passwords from the start? Set `Seed__AdminPassword` and `Seed__ProprietorPassword`
**before** the first run. To rotate one later:

```bash
dotnet run -- reset-password admin                  # generates a new strong password
dotnet run -- reset-password proprietor MyNewPass1  # sets a specific password
```

Admin, Proprietor and Secretary are **singleton accounts** — exactly one of each is seeded,
their role is picked automatically from the email at sign-in, and they cannot be created or
duplicated from the Teachers page (that page creates Teachers only).

### Demo accounts (Development only)

With `Demo:Seed` on (the default in Development) sample accounts are created so every page can be
reviewed straight away. **All demo passwords are `Demo1234!`**

| Role | Email |
|---|---|
| Teacher | `teacher@demo.defirdaus.local` |
| Secretary | `secretary@demo.defirdaus.local` |
| Student | `student@demo.defirdaus.local` |
| One test student per class | `test.basic1@demo.defirdaus.local` … `test.ss3@demo.defirdaus.local` |

On the sign-in page, choose the **Teacher** or **Student** card, then type the email and password.
Demo students have scores, published report cards and a full term of attendance — each student sees
only their own record. Turn the sample data off with `Demo:Seed=false`; it only ever runs in
Development, and it never touches a real Admin, Proprietor or Secretary password.

Passwords must be at least **8 characters** — that's the only rule.

---

## 👥 Who sees what

- **Admin** — dashboard, teacher accounts, students, class assignments, attendance and report cards.
- **Proprietor** — read-only overview of students, teachers, attendance and report cards, plus
  **countersigning** report sheets before they can be published.
- **Secretary** — enrols and edits students, manages teachers and class assignments,
  checks attendance reports.
- **Teacher** — marks the daily register, enters CA/Exam scores and behaviour ratings,
  picks the subjects each student offers, signs their sheets, and sees who has opened each card.
- **Student** — a read-only view of their own attendance, results and published report cards.

### How a report card gets published

1. The class teacher enters the scores and clicks **Sign this sheet**.
2. The Proprietor opens **Report Cards**, reviews the sheet and clicks **Countersign**.
3. The teacher can now **Publish**. Until both signatures are present the server refuses.

Each signature stores the signer's name and the date/time, and both are printed on the card.
Unpublishing hides the card from the student again. Once a sheet is signed it locks, so the
signed copy is always the copy that was checked.

---

## 🗂️ Project structure

```
Controllers/   Business logic — Account, Admin, Secretary, Teacher, Student, Users, Students…
Views/         Razor pages, one folder per area
Helpers/       SubjectCatalog, AttendanceService, ReportCardAssembler, PortalLookup
Curriculum/    The Nigerian subject lists, one file per class
Data/          DbContext, migrations, demo seeder
Models/        Entities and view models
wwwroot/       Static files — the single white-and-wine CSS system, JS, crest, uploads
```

---

## ⚙️ Configuration

School details live in `appsettings.json` under `SchoolSettings` — name, motto, proprietor,
address, phone, email, bank details and term fees. Update them for your own school.
Never commit a real database password: use user-secrets locally and environment variables in production.

For production configuration, secrets, GitHub and hosting steps, see **[DEPLOYMENT.md](DEPLOYMENT.md)**.

---

## 🛠️ Troubleshooting

| Problem | Fix |
|---|---|
| *"Unable to locate Local Database Runtime"* | Install MySQL from https://dev.mysql.com/downloads/mysql/ |
| *"Connection timeout"* | Make sure the MySQL service is running (Windows Services) |
| *"Access denied for user 'root'"* | Re-set the connection string (see Quick start) with the correct password |
| *"Port 5080 already in use"* | Run `dotnet run --urls "http://localhost:5081"` |
| Locked out after 5 wrong passwords | Wait 10 minutes, or reset: `dotnet run -- reset-password <email> <new-password>` |

---

## 🔒 Security

- Passwords hashed with ASP.NET Core Identity; minimum 8 characters
- Role-based authorization on every action, CSRF tokens on all forms
- Account lockout after 5 failed sign-ins (10 minutes)
- Session timeout after 30 minutes of inactivity
- Real credentials kept out of the repo (user-secrets / environment variables)

---

## 🐳 Deployment

A ready-to-use `Dockerfile` is included, and GitHub Actions builds the project on every push
to `main`. Before going live:

1. Change every default password — they are published here for demo purposes.
2. Move the MySQL connection string into an environment variable.
3. Set `AllowedHosts` to your domain.
4. Persist `wwwroot/uploads/` if you run in a container.
5. See **[DEPLOYMENT.md](DEPLOYMENT.md)** for the full checklist.

---

**De-Firdaus Schools Portal** · Built by muste-tech · © 2026
