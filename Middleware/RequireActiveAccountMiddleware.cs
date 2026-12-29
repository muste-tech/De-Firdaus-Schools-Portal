using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Middleware
{
    /// <summary>
    /// An account deactivated by Admin/Proprietor must lose access immediately, not
    /// just at its next sign-in. Identity checks <see cref="ApplicationUser.IsActive"/>
    /// only when signing in, so without this check an already-signed-in teacher keeps
    /// working until the cookie expires. Here the account is re-read from the database
    /// on every authenticated request; a deactivated (or deleted) account is signed
    /// out at once and sent back to the sign-in page. Static assets and the logout
    /// route stay reachable so sign-out itself never deadlocks.
    /// </summary>
    public class RequireActiveAccountMiddleware
    {
        private readonly RequestDelegate _next;
        public RequireActiveAccountMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> userManager)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var path = context.Request.Path.Value ?? "";

                var allowed = path.Equals("/Account/Logout", StringComparison.OrdinalIgnoreCase)
                              || context.Request.Path.StartsWithSegments("/css")
                              || context.Request.Path.StartsWithSegments("/js")
                              || context.Request.Path.StartsWithSegments("/images")
                              || context.Request.Path.StartsWithSegments("/lib");

                if (!allowed)
                {
                    var user = await userManager.GetUserAsync(context.User);
                    if (user == null || !user.IsActive)
                    {
                        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
                        context.Response.Redirect("/Home/Index");
                        return;
                    }
                }
            }

            await _next(context);
        }
    }

    public static class RequireActiveAccountMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequireActiveAccount(this IApplicationBuilder app)
            => app.UseMiddleware<RequireActiveAccountMiddleware>();
    }
}
