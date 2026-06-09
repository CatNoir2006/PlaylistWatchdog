using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PlaylistWatchdog.Backend.Data;
using PlaylistWatchdog.Backend.Services;

var builder = WebApplication.CreateBuilder(args);

// Ensure the database directory exists
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Data Source=/app/data/watchdog.db";

if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
{
    var path = connectionString.Substring("Data Source=".Length).Trim();
    var directory = Path.GetDirectoryName(path);
    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }
}

// Add Database Context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// Add HTTP Client Factory
builder.Services.AddHttpClient();

// Add Controllers and JSON options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

// Configure CORS for Local Development (Vite Dev Server)
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCors", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:5174")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Configure Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "PlaylistWatchdog.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Register Application Services
builder.Services.AddSingleton<SyncRegistry>();
builder.Services.AddScoped<IPlaylistReader, YtdlpPlaylistReader>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<PlaylistSyncProcessor>();

// Register YtdlpUpdateService as a shared Singleton & HostedService
builder.Services.AddSingleton<YtdlpUpdateService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<YtdlpUpdateService>());

// Register Background Scheduler Service
builder.Services.AddHostedService<PlaylistSchedulerService>();

var app = builder.Build();

// Auto-run migrations / database creation
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.EnsureCreated();
}

// Development configuration
if (app.Environment.IsDevelopment())
{
    app.UseCors("DevCors");
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Enforce authentication barrier middleware on API requests
app.UseMiddleware<SecurityMiddleware>();

// Serve Frontend SPA static files from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
