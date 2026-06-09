using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PlaylistWatchdog.Backend.Services
{
    public class YtdlpUpdateService : BackgroundService
    {
        private readonly ILogger<YtdlpUpdateService> _logger;
        private readonly string _ytDlpPath;
        private readonly bool _autoUpdateEnabled;

        public YtdlpUpdateService(IConfiguration configuration, ILogger<YtdlpUpdateService> logger)
        {
            _logger = logger;
            _ytDlpPath = configuration["Ytdlp:Path"] ?? "yt-dlp";

            var autoUpdateEnv = Environment.GetEnvironmentVariable("AUTO_UPDATE_YTDLP");
            if (!string.IsNullOrEmpty(autoUpdateEnv))
            {
                _autoUpdateEnabled = autoUpdateEnv.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                _autoUpdateEnabled = configuration.GetValue<bool>("Ytdlp:AutoUpdateEnabled", false);
            }
        }

        public async Task<string> GetVersionAsync()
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

                using var process = new Process { StartInfo = startInfo };
                process.Start();
                
                var version = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();

                return version.Trim();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get yt-dlp version.");
                return "Unknown / Not Installed";
            }
        }

        public async Task<string> UpdateYtdlpAsync()
        {
            _logger.LogInformation("Manually triggering yt-dlp update...");

            var outputSb = new StringBuilder();
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = _ytDlpPath,
                    Arguments = "-U",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = startInfo };
                process.Start();

                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();

                await process.WaitForExitAsync();

                var output = await outputTask;
                var error = await errorTask;

                outputSb.AppendLine(output);
                if (!string.IsNullOrEmpty(error))
                {
                    outputSb.AppendLine($"Error details: {error}");
                }

                _logger.LogInformation("yt-dlp update command completed. Exit code: {Code}", process.ExitCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to execute yt-dlp update process.");
                outputSb.AppendLine($"Exception occurred: {ex.Message}");
            }

            return outputSb.ToString();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_autoUpdateEnabled)
            {
                _logger.LogInformation("Automatic daily yt-dlp updates are disabled.");
                return;
            }

            _logger.LogInformation("Automatic daily yt-dlp updates are enabled. Scheduler started.");

            // Wait 5 minutes after startup before doing the first update check
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Running scheduled automatic daily update check for yt-dlp...");
                string result = await UpdateYtdlpAsync();
                _logger.LogInformation("Auto-update result:\n{Result}", result);

                // Wait 24 hours before checking again
                try
                {
                    await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }
}
