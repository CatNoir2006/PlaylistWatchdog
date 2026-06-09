using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PlaylistWatchdog.Backend.Data;
using PlaylistWatchdog.Backend.Models;

namespace PlaylistWatchdog.Backend.Services
{
    public class PlaylistSyncProcessor
    {
        private readonly AppDbContext _dbContext;
        private readonly IPlaylistReader _playlistReader;
        private readonly NotificationService _notificationService;
        private readonly ILogger<PlaylistSyncProcessor> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly int _defaultMaxItems;

        public PlaylistSyncProcessor(
            AppDbContext dbContext,
            IPlaylistReader playlistReader,
            NotificationService notificationService,
            IConfiguration configuration,
            IServiceProvider serviceProvider,
            ILogger<PlaylistSyncProcessor> logger)
        {
            _dbContext = dbContext;
            _playlistReader = playlistReader;
            _notificationService = notificationService;
            _serviceProvider = serviceProvider;
            _logger = logger;

            // Load safety limit from configuration or env var
            var maxItemsEnv = Environment.GetEnvironmentVariable("MAX_PLAYLIST_ITEMS");
            if (!string.IsNullOrEmpty(maxItemsEnv) && int.TryParse(maxItemsEnv, out var parsedLimit))
            {
                _defaultMaxItems = parsedLimit;
            }
            else
            {
                _defaultMaxItems = configuration.GetValue<int>("Ytdlp:MaxPlaylistItems", 10000);
            }
        }

        public async Task SyncPlaylistAsync(Guid playlistId)
        {
            // Load playlist without tracking to avoid state pollution and concurrency issues with SQLite
            var playlist = await _dbContext.Playlists
                .Include(p => p.Videos)
                .Include(p => p.NotificationChannels)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == playlistId);

            if (playlist == null)
            {
                _logger.LogWarning("Sync triggered for non-existent playlist ID: {Id}", playlistId);
                return;
            }

            _logger.LogInformation("Starting sync for playlist '{Name}' ({Url})", playlist.Name, playlist.Url);

            try
            {
                // 1. Read the playlist from the reader
                var rawScannedVideos = await _playlistReader.ReadPlaylistAsync(playlist.Url, _defaultMaxItems);

                // Deduplicate scanned videos by ID
                var scannedVideos = rawScannedVideos
                    .GroupBy(v => v.Id)
                    .Select(g => g.First())
                    .ToList();

                var changes = new List<ChangeLog>();
                var scannedIds = new HashSet<string>(scannedVideos.Select(v => v.Id));
                
                var now = DateTime.UtcNow;
                var videosToUpdate = new List<PlaylistVideo>();
                var videosToAdd = new List<PlaylistVideo>();

                // 2. Process each video in the scan
                foreach (var scanned in scannedVideos)
                {
                    var isPlaceholder = IsPlaceholderTitle(scanned.Title);
                    var existingVideo = playlist.Videos.FirstOrDefault(v => v.VideoId == scanned.Id);

                    if (existingVideo != null)
                    {
                        bool changed = false;
                        if (isPlaceholder)
                        {
                            if (existingVideo.IsPresent)
                            {
                                existingVideo.IsPresent = false;
                                existingVideo.LastSeen = now;
                                changed = true;

                                changes.Add(new ChangeLog
                                {
                                    PlaylistId = playlist.Id,
                                    VideoId = existingVideo.VideoId,
                                    Title = existingVideo.Title,
                                    Channel = existingVideo.Channel,
                                    ChangeType = ChangeType.Removed,
                                    Timestamp = now
                                });
                            }
                        }
                        else
                        {
                            if (!existingVideo.IsPresent)
                            {
                                existingVideo.IsPresent = true;
                                existingVideo.Title = scanned.Title;
                                existingVideo.Channel = scanned.Channel;
                                existingVideo.LastSeen = now;
                                changed = true;

                                changes.Add(new ChangeLog
                                {
                                    PlaylistId = playlist.Id,
                                    VideoId = existingVideo.VideoId,
                                    Title = scanned.Title,
                                    Channel = scanned.Channel,
                                    ChangeType = ChangeType.Reappeared,
                                    Timestamp = now
                                });
                            }
                            else
                            {
                                if (existingVideo.Title != scanned.Title || existingVideo.Channel != scanned.Channel)
                                {
                                    existingVideo.Title = scanned.Title;
                                    existingVideo.Channel = scanned.Channel;
                                    existingVideo.LastSeen = now;
                                    changed = true;
                                }
                                else if (now - existingVideo.LastSeen > TimeSpan.FromHours(1))
                                {
                                    existingVideo.LastSeen = now;
                                    changed = true;
                                }
                            }
                        }

                        if (changed)
                        {
                            videosToUpdate.Add(existingVideo);
                        }
                    }
                    else
                    {
                        videosToAdd.Add(new PlaylistVideo
                        {
                            PlaylistId = playlist.Id,
                            VideoId = scanned.Id,
                            Title = isPlaceholder ? "[Placeholder]" : scanned.Title,
                            Channel = isPlaceholder ? "Unknown" : scanned.Channel,
                            IsPresent = !isPlaceholder,
                            FirstSeen = now,
                            LastSeen = now
                        });
                    }
                }

                // 3. Detect physical removal
                foreach (var video in playlist.Videos.Where(v => v.IsPresent))
                {
                    if (!scannedIds.Contains(video.VideoId))
                    {
                        video.IsPresent = false;
                        video.LastSeen = now;
                        videosToUpdate.Add(video);

                        changes.Add(new ChangeLog
                        {
                            PlaylistId = playlist.Id,
                            VideoId = video.VideoId,
                            Title = video.Title,
                            Channel = video.Channel,
                            ChangeType = ChangeType.Removed,
                            Timestamp = now
                        });
                    }
                }

                // 4. Manual application of changes using a fresh context
                using (var writeScope = _serviceProvider.CreateScope())
                {
                    var db = writeScope.ServiceProvider.GetRequiredService<AppDbContext>();
                    
                    if (videosToAdd.Count > 0)
                    {
                        db.PlaylistVideos.AddRange(videosToAdd);
                    }
                    
                    if (videosToUpdate.Count > 0)
                    {
                        foreach (var v in videosToUpdate)
                        {
                            // Attach and mark as modified
                            db.Entry(v).State = EntityState.Modified;
                        }
                    }

                    if (changes.Count > 0)
                    {
                        db.ChangeLogs.AddRange(changes);
                    }

                    // Update playlist status
                    var pEntry = await db.Playlists.FindAsync(playlist.Id);
                    if (pEntry != null)
                    {
                        pEntry.LastChecked = now;
                        pEntry.LastSyncStatus = true;
                        pEntry.LastSyncError = null;
                    }

                    await db.SaveChangesAsync();
                }

                _logger.LogInformation("Successfully synced playlist '{Name}'. {Changes} changes, {Added} added, {Updated} updated.", 
                    playlist.Name, changes.Count, videosToAdd.Count, videosToUpdate.Count);

                // 5. Notifications
                if (changes.Count > 0 && playlist.NotificationChannels.Count > 0)
                {
                    await _notificationService.SendPlaylistChangesNotificationAsync(playlist, changes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred syncing playlist '{Name}'", playlist.Name);
                
                try
                {
                    using var errScope = _serviceProvider.CreateScope();
                    var db = errScope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var pEntry = await db.Playlists.FindAsync(playlistId);
                    if (pEntry != null)
                    {
                        pEntry.LastChecked = DateTime.UtcNow;
                        pEntry.LastSyncStatus = false;
                        pEntry.LastSyncError = ex.Message;
                        await db.SaveChangesAsync();
                    }
                }
                catch (Exception saveEx)
                {
                    _logger.LogError(saveEx, "Failed to save error status for playlist '{Name}'", playlist.Name);
                }
            }
        }

        private bool IsPlaceholderTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return true;

            var lower = title.ToLowerInvariant();
            return lower.Contains("[deleted video]") || 
                   lower.Contains("[private video]") ||
                   lower.Contains("[unavailable video]") ||
                   lower.Equals("deleted video") ||
                   lower.Equals("private video") ||
                   lower.Equals("unavailable video");
        }
    }
}
