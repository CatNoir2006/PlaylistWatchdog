using System.Collections.Generic;
using System.Threading.Tasks;

namespace PlaylistWatchdog.Backend.Services
{
    public record ParsedVideo(string Id, string Title, string Channel);

    public interface IPlaylistReader
    {
        Task<List<ParsedVideo>> ReadPlaylistAsync(string playlistUrl, int maxItems);
    }
}
