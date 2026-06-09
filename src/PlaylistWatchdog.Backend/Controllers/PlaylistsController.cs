using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PlaylistWatchdog.Backend.Data;
using PlaylistWatchdog.Backend.Models;
using PlaylistWatchdog.Backend.Services;

namespace PlaylistWatchdog.Backend.Controllers
{
    [ApiController]
    [Route("api/playlists")]
    public class PlaylistsController : ControllerBase
    {
        private readonly AppDbContext _dbContext;
        private readonly IServiceProvider _serviceProvider;
        private readonly SyncRegistry _syncRegistry;

        public PlaylistsController(AppDbContext dbContext, IServiceProvider serviceProvider, SyncRegistry syncRegistry)
        {
            _dbContext = dbContext;
            _serviceProvider = serviceProvider;
            _syncRegistry = syncRegistry;
        }

        public class PlaylistDto
        {
            public string Name { get; set; } = "";
            public string Url { get; set; } = "";
            public string CronExpressionOrInterval { get; set; } = "60";
            public List<NotificationChannelDto> NotificationChannels { get; set; } = new();
        }

        public class NotificationChannelDto
        {
            public NotificationType Type { get; set; }
            public string WebhookUrl { get; set; } = "";
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var playlists = await _dbContext.Playlists
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    url = p.Url,
                    cronExpressionOrInterval = p.CronExpressionOrInterval,
                    lastChecked = p.LastChecked,
                    lastSyncStatus = p.LastSyncStatus,
                    lastSyncError = p.LastSyncError,
                    totalVideos = p.Videos.Count,
                    missingVideos = p.Videos.Count(v => !v.IsPresent)
                })
                .ToListAsync();

            return Ok(playlists);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var playlist = await _dbContext.Playlists
                .Include(p => p.NotificationChannels)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    url = p.Url,
                    cronExpressionOrInterval = p.CronExpressionOrInterval,
                    lastChecked = p.LastChecked,
                    lastSyncStatus = p.LastSyncStatus,
                    lastSyncError = p.LastSyncError,
                    notificationChannels = p.NotificationChannels.Select(n => new
                    {
                        type = n.Type,
                        webhookUrl = n.WebhookUrl
                    })
                })
                .FirstOrDefaultAsync(p => p.id == id);

            if (playlist == null) return NotFound(new { error = "Playlist nicht gefunden" });
            return Ok(playlist);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PlaylistDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Url))
            {
                return BadRequest(new { error = "Name und URL sind Pflichtfelder" });
            }

            var playlist = new Playlist
            {
                Name = dto.Name,
                Url = dto.Url,
                CronExpressionOrInterval = dto.CronExpressionOrInterval
            };

            foreach (var channel in dto.NotificationChannels)
            {
                if (!string.IsNullOrWhiteSpace(channel.WebhookUrl))
                {
                    playlist.NotificationChannels.Add(new NotificationChannel
                    {
                        PlaylistId = playlist.Id,
                        Type = channel.Type,
                        WebhookUrl = channel.WebhookUrl
                    });
                }
            }

            _dbContext.Playlists.Add(playlist);
            await _dbContext.SaveChangesAsync();

            // Trigger an initial sync in the background so the user gets immediate results
            _ = Task.Run(async () =>
            {
                if (!_syncRegistry.TryRegisterSync(playlist.Id)) return;
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var syncProcessor = scope.ServiceProvider.GetRequiredService<PlaylistSyncProcessor>();
                    await syncProcessor.SyncPlaylistAsync(playlist.Id);
                }
                catch
                {
                    // Swallowed: error will be updated on the playlist entity by the sync processor itself
                }
                finally
                {
                    _syncRegistry.UnregisterSync(playlist.Id);
                }
            });

            return CreatedAtAction(nameof(GetById), new { id = playlist.Id }, new { id = playlist.Id });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] PlaylistDto dto)
        {
            var playlist = await _dbContext.Playlists
                .Include(p => p.NotificationChannels)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (playlist == null) return NotFound(new { error = "Playlist nicht gefunden" });

            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Url))
            {
                return BadRequest(new { error = "Name und URL sind Pflichtfelder" });
            }

            playlist.Name = dto.Name;
            playlist.Url = dto.Url;
            playlist.CronExpressionOrInterval = dto.CronExpressionOrInterval;

            // Remove existing notification channels
            _dbContext.NotificationChannels.RemoveRange(playlist.NotificationChannels);
            playlist.NotificationChannels.Clear();

            // Add new ones
            foreach (var channel in dto.NotificationChannels)
            {
                if (!string.IsNullOrWhiteSpace(channel.WebhookUrl))
                {
                    playlist.NotificationChannels.Add(new NotificationChannel
                    {
                        PlaylistId = playlist.Id,
                        Type = channel.Type,
                        WebhookUrl = channel.WebhookUrl
                    });
                }
            }

            await _dbContext.SaveChangesAsync();
            return Ok(new { message = "Playlist aktualisiert" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var playlist = await _dbContext.Playlists.FindAsync(id);
            if (playlist == null) return NotFound(new { error = "Playlist nicht gefunden" });

            _dbContext.Playlists.Remove(playlist);
            await _dbContext.SaveChangesAsync();

            return Ok(new { message = "Playlist gelöscht" });
        }

        [HttpPost("{id}/sync")]
        public async Task<IActionResult> SyncNow(Guid id)
        {
            var playlistExists = await _dbContext.Playlists.AnyAsync(p => p.Id == id);
            if (!playlistExists) return NotFound(new { error = "Playlist nicht gefunden" });

            if (!_syncRegistry.TryRegisterSync(id))
            {
                return Conflict(new { error = "Synchronisierung läuft bereits für diese Playlist" });
            }

            try
            {
                // Run manual sync synchronously in the context of this API call
                using var scope = _serviceProvider.CreateScope();
                var syncProcessor = scope.ServiceProvider.GetRequiredService<PlaylistSyncProcessor>();
                await syncProcessor.SyncPlaylistAsync(id);
            }
            finally
            {
                _syncRegistry.UnregisterSync(id);
            }

            // Fetch and return the updated metadata
            var updated = await _dbContext.Playlists
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    url = p.Url,
                    cronExpressionOrInterval = p.CronExpressionOrInterval,
                    lastChecked = p.LastChecked,
                    lastSyncStatus = p.LastSyncStatus,
                    lastSyncError = p.LastSyncError,
                    totalVideos = p.Videos.Count,
                    missingVideos = p.Videos.Count(v => !v.IsPresent)
                })
                .FirstOrDefaultAsync(p => p.id == id);

            return Ok(updated);
        }
    }
}
