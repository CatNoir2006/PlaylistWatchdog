using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PlaylistWatchdog.Backend.Models;

namespace PlaylistWatchdog.Backend.Services
{
    public class NotificationService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(IHttpClientFactory httpClientFactory, ILogger<NotificationService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task SendPlaylistChangesNotificationAsync(Playlist playlist, List<ChangeLog> changes)
        {
            _logger.LogInformation("Sending notifications for {ChangeCount} changes in playlist '{Name}'", changes.Count, playlist.Name);

            foreach (var channel in playlist.NotificationChannels)
            {
                try
                {
                    await SendNotificationInternalAsync(channel.Type, channel.WebhookUrl, playlist.Name, playlist.Url, changes);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send notification to channel {Type} ({Url})", channel.Type, channel.WebhookUrl);
                }
            }
        }

        public async Task SendTestNotificationAsync(NotificationType type, string url)
        {
            _logger.LogInformation("Sending test notification to: {Url} (Type: {Type})", url, type);

            var testChanges = new List<ChangeLog>
            {
                new()
                {
                    PlaylistId = Guid.Empty,
                    VideoId = "dQw4w9WgXcQ",
                    Title = "Test Video - Never Gonna Give You Up",
                    Channel = "Test Channel",
                    ChangeType = ChangeType.Removed,
                    Timestamp = DateTime.UtcNow
                }
            };

            await SendNotificationInternalAsync(type, url, "Test-Playlist", "https://www.youtube.com/playlist?list=PL_TEST", testChanges, isTest: true);
        }

        private async Task SendNotificationInternalAsync(
            NotificationType type, 
            string url, 
            string playlistName, 
            string playlistUrl,
            List<ChangeLog> changes,
            bool isTest = false)
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(15);

            switch (type)
            {
                case NotificationType.Discord:
                    await SendDiscordNotificationAsync(client, url, playlistName, playlistUrl, changes, isTest);
                    break;
                case NotificationType.Ntfy:
                    await SendNtfyNotificationAsync(client, url, playlistName, changes, isTest);
                    break;
                case NotificationType.Webhook:
                    await SendWebhookNotificationAsync(client, url, playlistName, playlistUrl, changes, isTest);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), $"Unsupported notification type: {type}");
            }
        }

        private async Task SendDiscordNotificationAsync(
            HttpClient client, 
            string url, 
            string playlistName, 
            string playlistUrl,
            List<ChangeLog> changes,
            bool isTest)
        {
            var title = isTest 
                ? "🔔 Playlist Watchdog: Test-Benachrichtigung"
                : $"⚠️ Playlist Watchdog: Änderungen in '{playlistName}'";

            var fields = new List<object>();
            
            // Limit to 20 changes to avoid hitting Discord embed limits
            var itemsToDisplay = changes.Take(20).ToList();

            foreach (var change in itemsToDisplay)
            {
                var typeEmoji = change.ChangeType == ChangeType.Removed ? "❌ Entfernt" : "✅ Wieder da";
                fields.Add(new
                {
                    name = $"{typeEmoji}: {change.Title}",
                    value = $"Kanal: {change.Channel}\nID: `{change.VideoId}`\n[Auf YouTube ansehen](https://www.youtube.com/watch?v={change.VideoId})",
                    inline = false
                });
            }

            if (changes.Count > 20)
            {
                fields.Add(new
                {
                    name = "Und weitere...",
                    value = $"Es wurden insgesamt {changes.Count - 20} weitere Änderungen in diesem Durchlauf erkannt.",
                    inline = false
                });
            }

            var embed = new
            {
                title = title,
                description = $"[Link zur überwachten Playlist]({playlistUrl})",
                color = changes.Any(c => c.ChangeType == ChangeType.Removed) ? 15158332 : 3066993, // Red (15158332) or Green (3066993)
                fields = fields,
                timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            };

            var payload = new
            {
                embeds = new[] { embed }
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Discord returned status code {response.StatusCode}: {responseContent}");
            }
        }

        private async Task SendNtfyNotificationAsync(
            HttpClient client, 
            string url, 
            string playlistName, 
            List<ChangeLog> changes,
            bool isTest)
        {
            var title = isTest 
                ? $"Test-Benachrichtigung: Playlist Watchdog"
                : $"Playlist Watchdog: {playlistName}";

            var sb = new StringBuilder();
            foreach (var change in changes)
            {
                var actionStr = change.ChangeType == ChangeType.Removed ? "Entfernt" : "Wieder da";
                sb.AppendLine($"{actionStr}: {change.Title} ({change.Channel}) - https://www.youtube.com/watch?v={change.VideoId}");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(sb.ToString(), Encoding.UTF8, "text/plain");
            request.Headers.Add("Title", title);
            
            var priorityTag = changes.Any(c => c.ChangeType == ChangeType.Removed) ? "warning,skull" : "partying_face";
            request.Headers.Add("Tags", priorityTag);

            var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"ntfy returned status code {response.StatusCode}: {responseContent}");
            }
        }

        private async Task SendWebhookNotificationAsync(
            HttpClient client, 
            string url, 
            string playlistName, 
            string playlistUrl,
            List<ChangeLog> changes,
            bool isTest)
        {
            var payload = new
            {
                @event = isTest ? "test_notification" : "playlist_changed",
                playlistName = playlistName,
                playlistUrl = playlistUrl,
                timestamp = DateTime.UtcNow,
                changes = changes.Select(c => new
                {
                    videoId = c.VideoId,
                    title = c.Title,
                    channel = c.Channel,
                    changeType = c.ChangeType.ToString(),
                    timestamp = c.Timestamp
                })
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Webhook returned status code {response.StatusCode}: {responseContent}");
            }
        }
    }
}
