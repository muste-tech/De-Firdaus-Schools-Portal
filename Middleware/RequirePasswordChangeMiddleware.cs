using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Middleware
{
    /// <summary>
    /// Accounts issued a temporary/generated password (<see cref="ApplicationUser.MustChangePassword"/>)
    /// are funnelled to the change-password page after sign-in and cannot reach any other
    /// page until they have chosen their own password. Sign-out stays reachable so nobody
    /// is trapped. The redirect is a URL logical check, so it can't be bypassed by typing
    /// a portal address directly.
    /// </summary>
    public class RequirePasswordChangeMiddleware
    {
        private readonly RequestDelegate _next;
        public RequirePasswordChangeMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> userManager)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var path = context.Request.Path.Value ?? "";

                var allowed = path.Equals("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase)
                              || path.Equals("/Account/Logout", StringComparison.OrdinalIgnoreCase)
                              || context.Request.Path.StartsWithSegments("/css")
                              || context.Request.Path.StartsWithSegments("/js")
                              || context.Request.Path.StartsWithSegments("/images")
                              || context.Request.Path.StartsWithSegments("/lib");

                if (!allowed)
                {
                    var user = await userManager.GetUserAsync(context.User);
                    if (user?.MustChangePassword == true)
                    {
                        context.Response.Redirect("/Account/ChangePassword");
                        return;
                    }
                }
            }

            await _next(context);
        }
    }

    public static class RequirePasswordChangeMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequirePasswordChange(this IApplicationBuilder app)
            => app.UseMiddleware<RequirePasswordChangeMiddleware>();
    }
}
