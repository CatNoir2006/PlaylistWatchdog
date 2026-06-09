using System;
using System.Collections.Generic;

namespace PlaylistWatchdog.Backend.Models
{
    public class Playlist
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string Name { get; set; }
        public required string Url { get; set; }
        public required string CronExpressionOrInterval { get; set; }
        public DateTime? LastChecked { get; set; }
        public bool? LastSyncStatus { get; set; } // true = Success, false = Failure, null = Never Run
        public string? LastSyncError { get; set; }

        // Navigation Properties
        public List<PlaylistVideo> Videos { get; set; } = new();
        public List<NotificationChannel> NotificationChannels { get; set; } = new();
        public List<ChangeLog> ChangeLogs { get; set; } = new();
    }
}
