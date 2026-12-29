using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Middleware;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 0. Behind a reverse proxy (Render/Railway/IIS/nginx/Docker), honour X-Forwarded-* headers.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// 1. MySQL Database
var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
              ?? throw new InvalidOperationException(
                  "Connection string 'DefaultConnection' is missing. Set it with " +
                  "'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"' for local " +
                  "development, or the ConnectionStrings__DefaultConnection environment variable in production.");

// Legacy rows may hold MySQL zero dates ('0000-00-00'); convert them to
// DateTime.MinValue instead of throwing on every read.
if (!connStr.Contains("ConvertZeroDateTime", StringComparison.OrdinalIgnoreCase) &&
    !connStr.Contains("AllowZeroDateTime", StringComparison.OrdinalIgnoreCase))
    connStr += ";AllowZeroDateTime=True;ConvertZeroDateTime=True";

if (connStr.Contains("__SET_IN_USER_SECRETS__", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "The database password is not configured.\n" +
        "Local development:\n" +
        "  dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Server=localhost;Port=3306;Database=DeFirdausPortalDb;User=root;Password=YOUR_PASSWORD;\"\n" +
        "Production:\n" +
        "  set the ConnectionStrings__DefaultConnection environment variable on the host.");
}

// Auto-detect hits the server at startup. If MySQL is not reachable yet (common on a cold
// container start) fall back to a pinned version so the app still boots and retries per request.
ServerVersion serverVersion;
try
{
    serverVersion = ServerVersion.AutoDetect(connStr);
}
catch (Exception ex)
{
    var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Startup");
    logger.LogWarning(ex, "Could not auto-detect the MySQL version. Falling back to 8.0.36.");
    serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connStr, serverVersion));

// 2. Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // One policy everywhere (the old code quietly allowed 6 characters in
    // production and a weaker rule in Development, while the Change Password
    // screen promised 8). Demo accounts still use "demo1234!" which satisfies this.
    options.Password.RequiredLength         = PasswordHelper.MinLength;
    // School-friendly: length is the rule; no forced uppercase/digit mix, so
    // simple memorable passwords (e.g. a word + year) are allowed everywhere.
    options.Password.RequireDigit           = false;
    options.Password.RequireUppercase       = false;
    options.Password.RequireLowercase       = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(10);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers      = true;
    options.User.RequireUniqueEmail         = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// 3. Cookie
var sessionMinutes = builder.Configuration.GetValue("SchoolSettings:SessionTimeoutMinutes", 30);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath        = "/Home/Index";
    options.LogoutPath       = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan   = TimeSpan.FromMinutes(sessionMinutes);
    options.Cookie.SameSite  = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Sign-in cookies and antiforgery tokens are encrypted with keys that must outlive a restart.
// Without this, every deploy or restart signs everybody out and invalidates open forms.
var keysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(keysPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// 4. MVC + Session
builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout        = TimeSpan.FromMinutes(sessionMinutes);
    options.Cookie.HttpOnly    = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// 5. Seed roles and default accounts.
//    Wrapped so a database hiccup reports a clear message instead of a raw stack trace,
//    and so seeding is skipped entirely when explicitly disabled (e.g. repeated container starts).
var runMigrations = builder.Configuration.GetValue("Database:RunMigrationsOnStartup", true);
var seedData      = builder.Configuration.GetValue("Database:SeedOnStartup", true);

if (runMigrations || seedData)
{
    using var scope = app.Services.CreateScope();
    var logger      = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var db          = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    try
    {
        if (runMigrations)
        {
            await db.Database.MigrateAsync();
            EnsureUploadDirectories(builder.Environment, logger);
        }

        // Maintenance command: rotate an account password without a web session.
        //   dotnet run -- reset-password admin            (generates a strong password)
        //   dotnet run -- reset-password proprietor MyNewPass1
        var resetIndex = Array.FindIndex(args, a => string.Equals(a, "reset-password", StringComparison.OrdinalIgnoreCase));
        if (resetIndex >= 0 && resetIndex + 1 < args.Length)
        {
            var target   = args[resetIndex + 1];
            var supplied = resetIndex + 2 < args.Length ? args[resetIndex + 2] : null;
            await ResetPasswordCommandAsync(userManager, target, supplied);
            return;
        }

        if (seedData)
        {
            string[] roles = Roles.All;
            foreach (var role in roles)
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));

            // Passwords are never hard-coded. Set Seed__AdminPassword / Seed__ProprietorPassword
            // on a fresh deployment; otherwise a strong random password is generated and logged once.
            await SeedAccountAsync(userManager, logger, Roles.Admin,
                builder.Configuration["Seed:AdminEmail"] ?? "abiodunayinde026@gmail.com",
                builder.Configuration["Seed:AdminPassword"],
                builder.Configuration["Seed:AdminName"] ?? "System Administrator");

            await SeedAccountAsync(userManager, logger, Roles.Proprietor,
                builder.Configuration["Seed:ProprietorEmail"] ?? "proprietor@defirdausschool.edu.ng",
                builder.Configuration["Seed:ProprietorPassword"],
                builder.Configuration["Seed:ProprietorName"] ?? "Alhaji Abdullahi Musa Al-Firdaus");

            // Every class's curriculum becomes Subject rows, and each active student is enrolled
            // in their class's subjects, so scores always point at a subject the student offers.
            await SubjectCatalog.SyncAsync(db, logger);

            // Demo accounts + sample class data, for reviewing every page locally.
            // Disable with Demo:Seed=false, or it never runs outside Development.
            if (builder.Environment.IsDevelopment() &&
                builder.Configuration.GetValue("Demo:Seed", true))
            {
                await DemoDataSeeder.SeedAsync(db, userManager, logger);
                await SubjectCatalog.SyncAsync(db, logger);
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Database startup failed. Confirm MySQL is running and the 'DefaultConnection' string is correct, " +
            "then run 'dotnet ef database update' once if the schema is out of date.");
        throw;
    }
}

// 6. Pipeline
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

// HTTPS redirection is only useful when an HTTPS endpoint exists. In many containers the app
// is served over plain HTTP behind a proxy that terminates TLS, which causes redirect loops.
// Turn off with Https:Redirect=false when the proxy handles TLS.
if (!app.Environment.IsDevelopment() &&
    builder.Configuration.GetValue("Https:Redirect", true))
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();

// Unknown URLs get a real page instead of an empty 404.
app.UseStatusCodePagesWithReExecute("/Home/NotFound", "?code={0}");

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
// Deactivated accounts are signed out on their next page, not just at next sign-in.
app.UseRequireActiveAccount();
// Must run after authentication: funnels temporary-password accounts to ChangePassword.
app.UseRequirePasswordChange();
app.UseNavigationAudit();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static void EnsureUploadDirectories(IWebHostEnvironment env, ILogger logger)
{
    try
    {
        Directory.CreateDirectory(Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "proofs"));
    }
    catch (Exception ex)
    {
        // Non-fatal: the app still runs, only proof-of-payment uploads would fail.
        logger.LogWarning(ex, "Could not create the uploads directory. Payment proof uploads may fail.");
    }
}

static async Task SeedAccountAsync(
    UserManager<ApplicationUser> userManager,
    ILogger logger,
    string role,
    string email,
    string? password,
    string fullName)
{
    if (await userManager.FindByEmailAsync(email) != null)
        return;

    // No password configured: generate a strong one and show it exactly once in the logs.
    var generated = string.IsNullOrWhiteSpace(password);
    password ??= GenerateStrongPassword();

    var user = new ApplicationUser
    {
        FullName       = fullName,
        UserName       = email,
        Email          = email,
        Role           = role,
        IsActive       = true,
        EmailConfirmed = true,
        LockoutEnabled = false,
        // A generated seed password must be changed at first sign-in.
        MustChangePassword = generated
    };

    var result = await userManager.CreateAsync(user, password);
    if (result.Succeeded)
    {
        await userManager.AddToRoleAsync(user, role);

        if (generated)
            logger.LogWarning(
                "Created {Role} account {Email} with a generated password: {Password} — " +
                "save it now, then change it after first login.",
                role, email, password);
        else
            logger.LogWarning(
                "Created {Role} account {Email} using the configured password. Change it after first login.",
                role, email);
    }
    else
    {
        logger.LogWarning("Could not seed {Role} account {Email}: {Errors}", role, email,
            string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}

static async Task ResetPasswordCommandAsync(
    UserManager<ApplicationUser> userManager,
    string target,
    string? newPassword)
{
    var user = target.Contains('@')
        ? await userManager.FindByEmailAsync(target)
        : (await userManager.GetUsersInRoleAsync(target)).FirstOrDefault();

    if (user == null)
    {
        Console.WriteLine($"No account found for '{target}'. Use an email address or a role name (Admin, Proprietor, Secretary, Teacher, Student).");
        return;
    }

    var generated = string.IsNullOrWhiteSpace(newPassword);
    newPassword ??= GenerateStrongPassword();

    var token  = await userManager.GeneratePasswordResetTokenAsync(user);
    var result = await userManager.ResetPasswordAsync(user, token, newPassword);

    if (result.Succeeded)
    {
        user.MustChangePassword = true;
        // Clear any lockout from repeated failed attempts so the reset works at once.
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        await userManager.UpdateAsync(user);
        Console.WriteLine($"Password updated for {user.Email}{(generated ? $"\nNew password: {newPassword}" : "")}");
        Console.WriteLine("The user will be asked to change it at next sign-in.");
    }
    else
        Console.WriteLine("Reset failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
}

static string GenerateStrongPassword()
    // 20 chars from a CSPRNG (see PasswordHelper); guaranteed to satisfy the policy.
    => PasswordHelper.GenerateStaffPassword(length: 20);
