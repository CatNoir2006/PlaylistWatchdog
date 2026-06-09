# Stage 1: Build the Vue.js Frontend
FROM node:20-alpine AS frontend-build
WORKDIR /frontend

# Copy dependencies manifest and install
COPY src/playlistwatchdog-frontend/package.json src/playlistwatchdog-frontend/package-lock.json* ./
RUN npm install

# Copy source and build static bundle
COPY src/playlistwatchdog-frontend/ ./
RUN npm run build

# Stage 2: Build the ASP.NET Core Backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /src

# Copy solution and project definitions
COPY PlaylistWatchdog.slnx ./
COPY src/PlaylistWatchdog.Backend/PlaylistWatchdog.Backend.csproj src/PlaylistWatchdog.Backend/
RUN dotnet restore src/PlaylistWatchdog.Backend/PlaylistWatchdog.Backend.csproj

# Copy C# sources
COPY src/PlaylistWatchdog.Backend/ src/PlaylistWatchdog.Backend/

# Copy static frontend assets from Stage 1 into backend wwwroot
COPY --from=frontend-build /frontend/dist /src/src/PlaylistWatchdog.Backend/wwwroot/

# Publish backend
WORKDIR /src/src/PlaylistWatchdog.Backend
RUN dotnet publish -c Release -o /app/publish

# Stage 3: Final runtime environment
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as root temporarily to install system dependencies
USER root

# Install Python 3, curl, and certificates
RUN apt-get update && apt-get install -y \
    python3 \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Create a writeable binary directory for yt-dlp so it can self-update at runtime
RUN mkdir -p /app/bin && \
    curl -L https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp -o /app/bin/yt-dlp && \
    chmod a+rx /app/bin/yt-dlp

# Set environment PATH to prioritize the writeable yt-dlp binary directory
ENV PATH="/app/bin:${PATH}"

# Default container configurations
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV SECURITY_ENABLED=false
ENV ADMIN_PASSWORD=admin
ENV AUTO_UPDATE_YTDLP=true
ENV MAX_PLAYLIST_ITEMS=10000

# Copy published backend artifacts (as root so we can fix ownership next)
COPY --from=backend-build /app/publish .

# Create volume mount directory for SQLite persistence
RUN mkdir -p /app/data

# Assign ownership of the entire /app tree to the built-in non-root dotnet user (app:1654)
RUN chown -R app:app /app

# Declare /app/data as a volume so Docker preserves it across container recreates
VOLUME /app/data

# Copy the entrypoint script that fixes data dir permissions and drops to non-root
COPY entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh

EXPOSE 8080

# Start as root so the entrypoint can fix bind-mount ownership,
# then it drops to the 'app' user via runuser.
ENTRYPOINT ["/app/entrypoint.sh"]
