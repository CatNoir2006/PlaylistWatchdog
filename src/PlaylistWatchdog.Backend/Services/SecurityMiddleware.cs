using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace PlaylistWatchdog.Backend.Services
{
    public class SecurityMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly bool _securityEnabled;

        public SecurityMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;

            var securityEnabledEnv = Environment.GetEnvironmentVariable("SECURITY_ENABLED");
            if (!string.IsNullOrEmpty(securityEnabledEnv))
            {
                _securityEnabled = securityEnabledEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _securityEnabled = configuration.GetValue<bool>("Security:Enabled", false);
            }
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!_securityEnabled)
            {
                await _next(context);
                return;
            }

            var path = context.Request.Path.Value ?? "";

            // Protect all /api endpoints, except the auth status and login
            if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
            {
                if (path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase) ||
                    path.Equals("/api/auth/status", StringComparison.OrdinalIgnoreCase))
                {
                    await _next(context);
                    return;
                }

                if (context.User.Identity == null || !context.User.Identity.IsAuthenticated)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"error\": \"Nicht autorisiert. Bitte einloggen.\"}");
                    return;
                }
            }

            await _next(context);
        }
    }
}
