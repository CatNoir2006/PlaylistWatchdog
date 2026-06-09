using System;

namespace PlaylistWatchdog.Backend.Models
{
    public enum NotificationType
    {
        Discord = 0,
        Ntfy = 1,
        Webhook = 2
    }

    public class NotificationChannel
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlaylistId { get; set; }
        public NotificationType Type { get; set; }
        public required string WebhookUrl { get; set; }
        public string? ConfigJson { get; set; }

        // Navigation Property
        public Playlist? Playlist { get; set; }
    }
}
