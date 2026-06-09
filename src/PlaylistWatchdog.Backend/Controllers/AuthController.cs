using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace PlaylistWatchdog.Backend.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly bool _securityEnabled;
        private readonly string _adminPassword;

        public AuthController(IConfiguration configuration)
        {
            var securityEnabledEnv = Environment.GetEnvironmentVariable("SECURITY_ENABLED");
            if (!string.IsNullOrEmpty(securityEnabledEnv))
            {
                _securityEnabled = securityEnabledEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _securityEnabled = configuration.GetValue<bool>("Security:Enabled", false);
            }

            _adminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? 
                             configuration["Security:AdminPassword"] ?? 
                             "admin"; // Fallback to "admin" if not set
        }

        public class LoginRequest
        {
            public string Password { get; set; } = "";
        }

        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                securityEnabled = _securityEnabled,
                isAuthenticated = User.Identity?.IsAuthenticated ?? false
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!_securityEnabled)
            {
                return Ok(new { message = "Security is disabled. Access is wide open." });
            }

            if (request.Password == _adminPassword)
            {
                var claims = new List<Claim> { new Claim(ClaimTypes.Name, "Admin") };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                });

                return Ok(new { message = "Logged in successfully" });
            }

            return Unauthorized(new { error = "Falsches Passwort" });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { message = "Logged out successfully" });
        }
    }
}
