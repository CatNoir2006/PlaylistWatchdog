using System;

namespace PlaylistWatchdog.Backend.Models
{
    public enum ChangeType
    {
        Removed = 0,
        Reappeared = 1
    }

    public class ChangeLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlaylistId { get; set; }
        public required string VideoId { get; set; }
        public required string Title { get; set; }
        public required string Channel { get; set; }
        public ChangeType ChangeType { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        // Navigation Property
        public Playlist? Playlist { get; set; }
    }
}
