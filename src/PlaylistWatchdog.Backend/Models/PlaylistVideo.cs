using System;

namespace PlaylistWatchdog.Backend.Models
{
    public class PlaylistVideo
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlaylistId { get; set; }
        public required string VideoId { get; set; }
        public required string Title { get; set; }
        public required string Channel { get; set; }
        public bool IsPresent { get; set; } = true;
        public DateTime FirstSeen { get; set; } = DateTime.UtcNow;
        public DateTime LastSeen { get; set; } = DateTime.UtcNow;

        // Navigation Property
        public Playlist? Playlist { get; set; }
    }
}
