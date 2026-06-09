using System;
using System.Collections.Concurrent;

namespace PlaylistWatchdog.Backend.Services
{
    public class SyncRegistry
    {
        private readonly ConcurrentDictionary<Guid, byte> _activeSyncs = new();

        public bool TryRegisterSync(Guid playlistId)
        {
            return _activeSyncs.TryAdd(playlistId, 0);
        }

        public void UnregisterSync(Guid playlistId)
        {
            _activeSyncs.TryRemove(playlistId, out _);
        }

        public bool IsSyncing(Guid playlistId)
        {
            return _activeSyncs.ContainsKey(playlistId);
        }
    }
}
