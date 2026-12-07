# Deployment Guide — De-Firdaus Schools Portal

This app is an ASP.NET Core 8 MVC app backed by MySQL 8. It builds and runs; the steps below cover
what to set before it is public.

---

## 1. What was wrong (fixed)

| Problem | Effect | Fix |
|---|---|---|
| The local MySQL database (`DeFirdausPortalDb`) had a **schema from a different version of the app** | App **crashed on startup**: `Table 'admissionapplications' already exists` | The app now creates its schema from its own migration. The stale DB was backed up and rebuilt. |
| Migration history listed `20260904…_InitialCreate` / `…1`, but the code's migration is `20260611215714_InitialCreate` | EF tried to re-run table creation | Same fix — history and code now match. |
| 6 views referenced by controllers didn't exist | 500 errors on Create User, Record Salary, Record Expense, Access Denied, and the public Admissions page | Views created. |
| `ExamSessions` / `PendingQuestions` pages posted to actions that didn't exist | CBT exam creation and question approval were dead | Removed with the CBT feature (see §7). |
| `Receipt` action had no view | 404/500 on printing a receipt | `Receipt.cshtml` added and linked from Payments. |
| Hard-coded DB password + seeded passwords in `Program.cs` | Secrets in source; no environment override | Read from configuration / environment. |
| No `.gitignore` — `bin/`, `obj/`, uploads would be committed | Bloated repo, possible secret leak | Added. |
| `UseHttpsRedirection` always on | Redirect loops behind a proxy | Now configurable, forwarded headers honoured. |

---

## 2. MySQL — is it connected?

**Locally: yes.** MySQL 8.0.44 is running on `localhost:3306`, and the app now creates and uses
`DeFirdausPortalDb` with 20 tables plus the two default accounts.

The connection string lives **outside the repository** in .NET user-secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=DeFirdausPortalDb;User=root;Password=YOUR_PASSWORD;"
```

`appsettings.json` only contains a placeholder (`Password=__SET_IN_USER_SECRETS__`), and the app refuses
to start until a real password is supplied. User-secrets are stored per-user under
`%APPDATA%\Microsoft\UserSecrets\` and are never committed.

For any hosted environment, **override the connection string with an environment variable**:

```
ConnectionStrings__DefaultConnection = Server=<host>;Port=3306;Database=<db>;User=<user>;Password=<password>;SslMode=Required;
```

Most MySQL hosts (PlanetScale, Aiven, Railway, Azure MySQL) require `SslMode=Required` or
`SslMode=VerifyFull`.

---

## 3. GitHub — is it connected?

**No.** The folder was not a git repository and had no remote. To put it on GitHub:

```bash
cd DeFirdausPortal
git init
git add .
git commit -m "De-Firdaus portal: fix startup, missing views, add deployment config"
git branch -M main
git remote add origin https://github.com/<your-user>/<your-repo>.git
git push -u origin main
```

`.gitignore` already excludes `bin/`, `obj/`, `wwwroot/uploads/`, and local secret files.

Before pushing, confirm `appsettings.json` does not contain the real production password. For a public
repo, replace it with a placeholder and set the real value via the host's environment variables.

---

## 4. Before going live — required

1. **Default passwords are already rotated.** The README no longer publishes them. Each account's
   password is generated on first run and appears once in the startup log, or set explicitly with
   `Seed__AdminPassword` / `Seed__ProprietorPassword` before the first start.

   Rotate at any time without the web UI:
   ```bash
   dotnet run -- reset-password admin
   dotnet run -- reset-password proprietor MyNewPass1
   ```

2. **The DB password is no longer in the repo.** It lives in user-secrets locally and in
   `ConnectionStrings__DefaultConnection` in production (section 2). The app stops with a clear
   error if it is missing.

3. **Set `AllowedHosts`** to your domain (e.g. `defirdausschool.edu.ng`) instead of `*`.

4. **Persist uploads.** Payment proofs and photos are written to `wwwroot/uploads/`. On containers
   this is wiped on redeploy — mount a volume at `/app/wwwroot/uploads`.

5. **HTTPS.** If your host terminates TLS at a proxy, leave `Https:Redirect` false and ensure the
   proxy sends `X-Forwarded-Proto`. If the app itself serves TLS, set it true.

6. **Payment gateways are simulated.** The README lists Paystack/Flutterwave/Opay, but no gateway
   SDK or API keys are wired up — payments are recorded manually (amount, method, reference).
   Real online checkout needs an integration before you advertise it.

---

## 5. Deploy options

### Option A — Docker (works on Render, Railway, Fly.io, VPS)

A `Dockerfile` is included (listens on port 8080).

```bash
docker build -t defirdaus-portal .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Server=...;Database=...;User=...;Password=...;SslMode=Required;" \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e Seed__AdminPassword="<strong-password>" \
  -e Seed__ProprietorPassword="<strong-password>" \
  defirdaus-portal
```

### Option B — Azure App Service

```bash
dotnet publish -c Release -o ./publish
# then deploy ./publish with the Azure CLI / VS Code, and add the connection string
# under Configuration → Connection strings → DefaultConnection.
```

### Option C — Any Linux VPS with systemd

```bash
dotnet publish -c Release -o /var/www/defirdaus
# systemd unit runs: dotnet /var/www/defirdaus/DeFirdausPortal.dll
# put nginx in front for TLS and set X-Forwarded-Proto
```

---

## 6. Verify after deploy

- `/` loads the public site.
- `/Home/Admissions` loads the application form and a test submission appears in Admin → Applications.
- Log in as Admin; the dashboard, Users, Notices, Class Assignments, and audit pages all render.
- Record a payment and open its receipt.
- Log in as Teacher, open a class, save a report card and mark attendance.
- Log in as a demo Student and as the demo Parent; both open the same portal, the parent for their child.
- Change the default passwords.

---

## 7. Known gaps (not deployment blockers)

- **Online payments are not live.** Fees, report-sheet and salary amounts are recorded manually by
  the school office. Paystack/Flutterwave checkout is planned; no card processing happens today.
- **`/Admin/Settings` is display-only** — school details come from `appsettings.json`, not the page.
- **No teacher self-service for subjects/classes** — assigned when the account is created.
- **Email is not configured** — MailKit/MimeKit are referenced but unused; there is no password-reset
  email flow.
