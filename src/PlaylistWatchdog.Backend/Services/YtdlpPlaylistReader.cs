using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace PlaylistWatchdog.Backend.Services
{
    public class YtdlpPlaylistReader : IPlaylistReader
    {
        private readonly ILogger<YtdlpPlaylistReader> _logger;
        private readonly string _ytDlpPath;
        private readonly bool _mockEnabled;

        public YtdlpPlaylistReader(IConfiguration configuration, ILogger<YtdlpPlaylistReader> logger)
        {
            _logger = logger;
            _ytDlpPath = configuration["Ytdlp:Path"] ?? "yt-dlp";
            
            // Allow explicit mock override via environment variable or appsettings
            var mockEnv = Environment.GetEnvironmentVariable("MOCK_YTDLP");
            if (!string.IsNullOrEmpty(mockEnv))
            {
                _mockEnabled = mockEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _mockEnabled = configuration.GetValue<bool>("Ytdlp:MockEnabled", false);
            }

            // Auto-enable mock if not explicit and yt-dlp is not available
            if (!_mockEnabled && !IsYtDlpAvailable())
            {
                _logger.LogWarning("yt-dlp was not found in PATH. Falling back to Mock Playlist Reader for local development.");
                _mockEnabled = true;
            }
        }

        public async Task<List<ParsedVideo>> ReadPlaylistAsync(string playlistUrl, int maxItems)
        {
            if (_mockEnabled)
            {
                return GetMockPlaylist(playlistUrl, maxItems);
            }

            _logger.LogInformation("Calling yt-dlp to read playlist: {Url} (Limit: {Limit})", playlistUrl, maxItems);

            var videos = new List<ParsedVideo>();
            
            var startInfo = new ProcessStartInfo
            {
                FileName = _ytDlpPath,
                Arguments = $"--flat-playlist -j --playlist-end {maxItems} \"{playlistUrl}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            
            try
            {
                process.Start();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start yt-dlp process at path: {Path}", _ytDlpPath);
                throw new Exception($"Failed to start yt-dlp at '{_ytDlpPath}'. Make sure it is installed and added to PATH.", ex);
            }

            using var reader = process.StandardOutput;
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var root = doc.RootElement;

                    string? id = null;
                    if (root.TryGetProperty("id", out var idProp)) id = idProp.GetString();

                    string? title = null;
                    if (root.TryGetProperty("title", out var titleProp)) title = titleProp.GetString();

                    string? channel = null;
                    if (root.TryGetProperty("uploader", out var uploaderProp)) channel = uploaderProp.GetString();
                    else if (root.TryGetProperty("channel", out var channelProp)) channel = channelProp.GetString();

                    if (!string.IsNullOrEmpty(id))
                    {
                        videos.Add(new ParsedVideo(
                            id, 
                            title ?? "Unknown Video", 
                            channel ?? "Unknown Channel"
                        ));
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse json line from yt-dlp output: {Line}", line);
                }
            }

            var errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                var errorOutput = await errorTask;
                _logger.LogError("yt-dlp process failed with exit code {ExitCode}. Error: {Error}", process.ExitCode, errorOutput);
                throw new Exception($"yt-dlp failed (exit code {process.ExitCode}): {errorOutput}");
            }

            _logger.LogInformation("Successfully parsed {Count} videos from playlist.", videos.Count);
            return videos;
        }

        private bool IsYtDlpAvailable()
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = _ytDlpPath,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var process = Process.Start(startInfo);
                process?.WaitForExit(3000);
                return process?.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private List<ParsedVideo> GetMockPlaylist(string url, int maxItems)
        {
            _logger.LogInformation("Generating mock playlist items for: {Url}", url);
            
            var items = new List<ParsedVideo>
            {
                new("dQw4w9WgXcQ", "Rick Astley - Never Gonna Give You Up", "RickAstleyVEVO"),
                new("9bZkp7q19f0", "PSY - GANGNAM STYLE (강남스타일) M/V", "officialpsy"),
                new("kJQP7kiw5Fk", "Luis Fonsi - Despacito ft. Daddy Yankee", "LuisFonsiVEVO"),
            };

            // Dynamic items to simulate changes based on the current timestamp (seconds/minutes)
            var currentSecond = DateTime.UtcNow.Second;

            // Item 4: present 60% of the time (changes every 10 seconds)
            if ((currentSecond / 10) % 2 == 0)
            {
                items.Add(new("L_jWHffIx5E", "Smash Mouth - All Star", "SmashMouthVEVO"));
            }

            // Item 5: present if seconds are even
            if (currentSecond % 2 == 0)
            {
                items.Add(new("y6120QOlsfU", "Darude - Sandstorm", "Darude"));
            }

            // Item 6: simulates a video that has been deleted (returns placeholder title)
            // If the seconds are between 40 and 59, we return it as "Deleted video"
            // If between 0 and 39, we return it with its normal title.
            if (currentSecond >= 40)
            {
                items.Add(new("3tmd-ClpJkA", "[Deleted video]", "Unknown Channel"));
            }
            else
            {
                items.Add(new("3tmd-ClpJkA", "a-ha - Take On Me", "a-ha"));
            }

            // Trim to maxItems if necessary
            if (items.Count > maxItems)
            {
                items = items.GetRange(0, maxItems);
            }

            return items;
        }
    }
}
