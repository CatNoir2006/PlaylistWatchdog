using Microsoft.EntityFrameworkCore;
using PlaylistWatchdog.Backend.Models;

namespace PlaylistWatchdog.Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Playlist> Playlists => Set<Playlist>();
        public DbSet<PlaylistVideo> PlaylistVideos => Set<PlaylistVideo>();
        public DbSet<ChangeLog> ChangeLogs => Set<ChangeLog>();
        public DbSet<NotificationChannel> NotificationChannels => Set<NotificationChannel>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Playlist Relationships with Cascade Delete
            modelBuilder.Entity<Playlist>()
                .HasMany(p => p.Videos)
                .WithOne(v => v.Playlist)
                .HasForeignKey(v => v.PlaylistId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Playlist>()
                .HasMany(p => p.ChangeLogs)
                .WithOne(c => c.Playlist)
                .HasForeignKey(c => c.PlaylistId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Playlist>()
                .HasMany(p => p.NotificationChannels)
                .WithOne(n => n.Playlist)
                .HasForeignKey(n => n.PlaylistId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique constraint on (PlaylistId, VideoId) to prevent duplicates within a playlist
            modelBuilder.Entity<PlaylistVideo>()
                .HasIndex(v => new { v.PlaylistId, v.VideoId })
                .IsUnique();
        }
    }
}
