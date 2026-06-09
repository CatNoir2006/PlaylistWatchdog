using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using PlaylistWatchdog.Backend.Models;
using PlaylistWatchdog.Backend.Services;

namespace PlaylistWatchdog.Backend.Controllers
{
    [ApiController]
    [Route("api/system")]
    public class SystemController : ControllerBase
    {
        private readonly YtdlpUpdateService _ytdlpUpdateService;
        private readonly NotificationService _notificationService;
        private readonly bool _autoUpdateEnabled;
        private readonly bool _securityEnabled;

        public SystemController(
            YtdlpUpdateService ytdlpUpdateService,
            NotificationService notificationService,
            IConfiguration configuration)
        {
            _ytdlpUpdateService = ytdlpUpdateService;
            _notificationService = notificationService;

            var autoUpdateEnv = Environment.GetEnvironmentVariable("AUTO_UPDATE_YTDLP");
            if (!string.IsNullOrEmpty(autoUpdateEnv))
            {
                _autoUpdateEnabled = autoUpdateEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _autoUpdateEnabled = configuration.GetValue<bool>("Ytdlp:AutoUpdateEnabled", false);
            }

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

        public class TestNotificationRequest
        {
            public NotificationType Type { get; set; }
            public string WebhookUrl { get; set; } = "";
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetSystemStatus()
        {
            var version = await _ytdlpUpdateService.GetVersionAsync();
            return Ok(new
            {
                ytdlpVersion = version,
                autoUpdateEnabled = _autoUpdateEnabled,
                securityEnabled = _securityEnabled
            });
        }

        [HttpPost("ytdlp/update")]
        public async Task<IActionResult> UpdateYtdlp()
        {
            var logs = await _ytdlpUpdateService.UpdateYtdlpAsync();
            return Ok(new { logs = logs });
        }

        [HttpPost("test-notification")]
        public async Task<IActionResult> TestNotification([FromBody] TestNotificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.WebhookUrl))
            {
                return BadRequest(new { error = "Webhook-URL darf nicht leer sein" });
            }

            try
            {
                await _notificationService.SendTestNotificationAsync(request.Type, request.WebhookUrl);
                return Ok(new { message = "Test-Benachrichtigung erfolgreich gesendet" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Fehler beim Senden: {ex.Message}" });
            }
        }
    }
}
