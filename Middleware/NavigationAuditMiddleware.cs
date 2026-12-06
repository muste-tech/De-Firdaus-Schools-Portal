using DeFirdausPortal.Data;
using DeFirdausPortal.Models;
using Microsoft.AspNetCore.Identity;

namespace DeFirdausPortal.Middleware
{
    public class NavigationAuditMiddleware
    {
        private readonly RequestDelegate _next;
        public NavigationAuditMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            try
            {
                if (context.User.Identity?.IsAuthenticated == true &&
                    context.Request.Method == "GET" &&
                    !context.Request.Path.StartsWithSegments("/css") &&
                    !context.Request.Path.StartsWithSegments("/js") &&
                    !context.Request.Path.StartsWithSegments("/images") &&
                    !context.Request.Path.StartsWithSegments("/uploads") &&
                    !context.Request.Path.StartsWithSegments("/lib"))
                {
                    var user = await userManager.GetUserAsync(context.User);
                    if (user != null)
                    {
                        var routeData  = context.GetRouteData();
                        var controller = routeData?.Values["controller"]?.ToString() ?? "";
                        var action     = routeData?.Values["action"]?.ToString() ?? "";
                        db.NavigationAudits.Add(new NavigationAudit
                        {
                            UserId     = user.Id,
                            UserName   = user.Email ?? "",
                            Role       = user.Role,
                            Controller = controller,
                            Action     = action,
                            Url        = context.Request.Path + context.Request.QueryString,
                            IpAddress  = context.Connection.RemoteIpAddress?.ToString() ?? "",
                            Timestamp  = DateTime.UtcNow
                        });
                        await db.SaveChangesAsync();
                    }
                }
            }
            catch { /* never block the request due to audit failure */ }
            await _next(context);
        }
    }

    public static class NavigationAuditMiddlewareExtensions
    {
        public static IApplicationBuilder UseNavigationAudit(this IApplicationBuilder app)
            => app.UseMiddleware<NavigationAuditMiddleware>();
    }
}
