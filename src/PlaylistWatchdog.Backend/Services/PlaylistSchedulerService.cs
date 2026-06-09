using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlaylistWatchdog.Backend.Data;
using PlaylistWatchdog.Backend.Models;

namespace PlaylistWatchdog.Backend.Services
{
    public class PlaylistSchedulerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly SyncRegistry _syncRegistry;
        private readonly ILogger<PlaylistSchedulerService> _logger;
        private readonly SemaphoreSlim _concurrencySemaphore = new(2, 2); // Limit to 2 concurrent scans

        public PlaylistSchedulerService(IServiceProvider serviceProvider, SyncRegistry syncRegistry, ILogger<PlaylistSchedulerService> logger)
        {
            _serviceProvider = serviceProvider;
            _syncRegistry = syncRegistry;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Playlist Scheduler Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndSchedulePlaylistsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during scheduling cycle.");
                }

                // Check schedules every 10 seconds
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }

            _logger.LogInformation("Playlist Scheduler Service is stopping.");
        }

        private async Task CheckAndSchedulePlaylistsAsync(CancellationToken stoppingToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var playlists = await dbContext.Playlists.ToListAsync(cancellationToken: stoppingToken);
            var now = DateTime.UtcNow;

            foreach (var playlist in playlists)
            {
                // Skip if this playlist is already syncing
                if (_syncRegistry.IsSyncing(playlist.Id))
                {
                    continue;
                }

                if (IsPlaylistDue(playlist, now))
                {
                    // Fire and forget the sync in a task, controlled by Semaphore
                    _ = Task.Run(async () =>
                    {
                        if (!_syncRegistry.TryRegisterSync(playlist.Id)) return;

                        await _concurrencySemaphore.WaitAsync(stoppingToken);
                        try
                        {
                            _logger.LogInformation("Triggering scheduled sync for playlist '{Name}'", playlist.Name);
                            
                            // Create a nested scope for this specific sync task to get a fresh DbContext and SyncProcessor
                            using var syncScope = _serviceProvider.CreateScope();
                            var processor = syncScope.ServiceProvider.GetRequiredService<PlaylistSyncProcessor>();
                            await processor.SyncPlaylistAsync(playlist.Id);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Scheduled sync failed for playlist '{Name}'", playlist.Name);
                        }
                        finally
                        {
                            _concurrencySemaphore.Release();
                            _syncRegistry.UnregisterSync(playlist.Id);
                        }
                    }, stoppingToken);
                }
            }
        }

        private bool IsPlaylistDue(Playlist playlist, DateTime now)
        {
            if (playlist.LastChecked == null)
            {
                return true;
            }

            var schedule = playlist.CronExpressionOrInterval.Trim();

            // 1. Check if it's a simple minute-based interval
            if (int.TryParse(schedule, out var minutes))
            {
                return now - playlist.LastChecked.Value >= TimeSpan.FromMinutes(minutes);
            }

            // 2. Otherwise try parsing as a Cron Expression
            try
            {
                var cron = Cronos.CronExpression.Parse(schedule, Cronos.CronFormat.Standard);
                var nextOccurrence = cron.GetNextOccurrence(playlist.LastChecked.Value);
                if (nextOccurrence.HasValue && now >= nextOccurrence.Value)
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse cron/interval expression '{Expression}' for playlist '{Name}'", schedule, playlist.Name);
            }

            return false;
        }
    }
}
