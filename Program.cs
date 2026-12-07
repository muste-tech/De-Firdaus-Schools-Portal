using DeFirdausPortal.Data;
using DeFirdausPortal.Helpers;
using DeFirdausPortal.Middleware;
using DeFirdausPortal.Models;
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
    // The demo password ("demo1234!") is only available outside Development builds,
    // so the relaxed rule below never applies to a real deployment.
    var demoMode = builder.Environment.IsDevelopment();

    options.Password.RequiredLength         = demoMode ? 8 : 6;
    options.Password.RequireDigit           = true;
    options.Password.RequireUppercase       = !demoMode;
    options.Password.RequireLowercase       = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(10);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers      = true;
    options.User.RequireUniqueEmail         = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// 3. Cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath        = "/Home/Index";
    options.LogoutPath       = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan   = TimeSpan.FromMinutes(30);
    options.Cookie.SameSite  = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// 4. MVC + Session
builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout        = TimeSpan.FromMinutes(30);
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
            string[] roles = { Roles.Admin, Roles.Proprietor, Roles.Secretary, Roles.Teacher, Roles.Student, Roles.Parent };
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
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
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
        EmailConfirmed = true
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
        Console.WriteLine($"Password updated for {user.Email}{(generated ? $"\nNew password: {newPassword}" : "")}");
    else
        Console.WriteLine("Reset failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
}

static string GenerateStrongPassword()
{
    // 20 chars from a safe alphabet; guaranteed to satisfy the Identity policy.
    const string letters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
    const string digits  = "23456789";
    const string symbols = "!@#$%&*?";
    var random = Random.Shared;

    var chars = new List<char>
    {
        letters[random.Next(letters.Length)],
        "ABCDEFGHJKLMNPQRSTUVWXYZ"[random.Next(22)],
        digits[random.Next(digits.Length)],
        symbols[random.Next(symbols.Length)]
    };

    const string all = letters + digits + symbols;
    while (chars.Count < 20)
        chars.Add(all[random.Next(all.Length)]);

    return string.Concat(chars.OrderBy(_ => random.Next()));
}
