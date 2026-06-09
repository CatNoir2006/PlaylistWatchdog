using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlaylistWatchdog.Backend.Data;
using PlaylistWatchdog.Backend.Models;

namespace PlaylistWatchdog.Backend.Controllers
{
    [ApiController]
    [Route("api")]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext _dbContext;

        public LogsController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("logs")]
        public async Task<IActionResult> GetGlobalLogs(
            [FromQuery] Guid? playlistId,
            [FromQuery] ChangeType? type,
            [FromQuery] int limit = 50,
            [FromQuery] int offset = 0)
        {
            var query = _dbContext.ChangeLogs
                .Include(c => c.Playlist)
                .AsQueryable();

            if (playlistId.HasValue && playlistId.Value != Guid.Empty)
            {
                query = query.Where(c => c.PlaylistId == playlistId.Value);
            }

            if (type.HasValue)
            {
                query = query.Where(c => c.ChangeType == type.Value);
            }

            var totalCount = await query.CountAsync();

            var logs = await query
                .OrderByDescending(c => c.Timestamp)
                .Skip(offset)
                .Take(limit)
                .Select(c => new
                {
                    id = c.Id,
                    playlistId = c.PlaylistId,
                    playlistName = c.Playlist != null ? c.Playlist.Name : "Unbekannte Playlist",
                    videoId = c.VideoId,
                    title = c.Title,
                    channel = c.Channel,
                    changeType = c.ChangeType,
                    timestamp = c.Timestamp
                })
                .ToListAsync();

            return Ok(new
            {
                total = totalCount,
                items = logs
            });
        }

        [HttpGet("playlists/{id}/videos")]
        public async Task<IActionResult> GetPlaylistVideos(
            Guid id,
            [FromQuery] string? search,
            [FromQuery] string status = "all", // "all", "present", "missing"
            [FromQuery] int limit = 50,
            [FromQuery] int offset = 0)
        {
            var playlistExists = await _dbContext.Playlists.AnyAsync(p => p.Id == id);
            if (!playlistExists) return NotFound(new { error = "Playlist nicht gefunden" });

            var query = _dbContext.PlaylistVideos
                .Where(v => v.PlaylistId == id)
                .AsQueryable();

            // Status filter
            if (status.Equals("present", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(v => v.IsPresent);
            }
            else if (status.Equals("missing", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(v => v.IsPresent == false);
            }

            // Search filter (ID, Title or Channel)
            if (!string.IsNullOrWhiteSpace(search))
            {
                var cleanSearch = search.Trim().ToLower();
                query = query.Where(v => v.VideoId.ToLower().Contains(cleanSearch) || 
                                         v.Title.ToLower().Contains(cleanSearch) || 
                                         v.Channel.ToLower().Contains(cleanSearch));
            }

            var totalCount = await query.CountAsync();

            var videos = await query
                .OrderBy(v => v.Title)
                .Skip(offset)
                .Take(limit)
                .Select(v => new
                {
                    id = v.Id,
                    videoId = v.VideoId,
                    title = v.Title,
                    channel = v.Channel,
                    isPresent = v.IsPresent,
                    firstSeen = v.FirstSeen,
                    lastSeen = v.LastSeen
                })
                .ToListAsync();

            return Ok(new
            {
                total = totalCount,
                items = videos
            });
        }

        [HttpGet("playlists/{id}/export")]
        public async Task<IActionResult> ExportPlaylist(Guid id, [FromQuery] string format = "csv")
        {
            var playlist = await _dbContext.Playlists
                .Include(p => p.Videos)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (playlist == null) return NotFound(new { error = "Playlist nicht gefunden" });

            if (format.Equals("json", StringComparison.OrdinalIgnoreCase))
            {
                var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(playlist.Videos.Select(v => new
                {
                    videoId = v.VideoId,
                    title = v.Title,
                    channel = v.Channel,
                    isPresent = v.IsPresent,
                    firstSeen = v.FirstSeen,
                    lastSeen = v.LastSeen
                }), new JsonSerializerOptions { WriteIndented = true });
                
                var fileName = $"{CleanFileName(playlist.Name)}_metadata.json";
                return File(jsonBytes, "application/json", fileName);
            }
            else // Default CSV
            {
                var sb = new StringBuilder();
                sb.AppendLine("VideoId,Title,Channel,IsPresent,FirstSeen,LastSeen");
                foreach (var v in playlist.Videos)
                {
                    var titleEscaped = v.Title.Replace("\"", "\"\"");
                    var channelEscaped = v.Channel.Replace("\"", "\"\"");
                    sb.AppendLine($"\"{v.VideoId}\",\"{titleEscaped}\",\"{channelEscaped}\",{v.IsPresent.ToString().ToLower()},\"{v.FirstSeen:yyyy-MM-dd HH:mm:ss}\",\"{v.LastSeen:yyyy-MM-dd HH:mm:ss}\"");
                }

                var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
                var fileName = $"{CleanFileName(playlist.Name)}_metadata.csv";
                return File(csvBytes, "text/csv", fileName);
            }
        }

        private string CleanFileName(string name)
        {
            var invalidChars = System.IO.Path.GetInvalidFileNameChars();
            var cleaned = new string(name.Where(c => !invalidChars.Contains(c)).ToArray());
            return cleaned.Replace(" ", "_");
        }
    }
}
