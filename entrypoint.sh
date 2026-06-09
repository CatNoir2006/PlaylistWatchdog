#!/bin/sh
set -e

# Fix ownership of the data directory for bind-mount compatibility
# (needed when Podman/Docker creates the host directory as a different UID)
chown -R app:app /app/data 2>/dev/null || true

# Drop privileges and start the application as the non-root 'app' user
exec runuser -u app -- dotnet PlaylistWatchdog.Backend.dll "$@"
