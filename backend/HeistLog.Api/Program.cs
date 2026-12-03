using HeistLog.Api.Hubs;
using HeistLog.Infrastructure;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity — OAuth only, no password login
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddOAuthProviders(builder.Configuration, builder.Environment);

// Keys that encrypt sign-in cookies live in Postgres, so a redeploy doesn't log everyone out.
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<AppDbContext>()
    .SetApplicationName("HeistLog");
builder.Services.AddGameServices(builder.Environment);
// Pictures live in S3-compatible storage (R2 in production, MinIO locally).
// Fail at startup (not on the first request) if any setting is missing, so a misconfigured deploy
// never passes the health check and replaces a working one.
builder.Services.AddOptions<HeistLog.Infrastructure.Storage.StorageOptions>()
    .Bind(builder.Configuration.GetSection("Storage:S3"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ServiceUrl), "Storage:S3:ServiceUrl is not set.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Bucket), "Storage:S3:Bucket is not set.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.AccessKey), "Storage:S3:AccessKey is not set.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.SecretKey), "Storage:S3:SecretKey is not set.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.PublicBaseUrl), "Storage:S3:PublicBaseUrl is not set.")
    .ValidateOnStart();

// Cookie — HttpOnly, SameSite=Lax required for OAuth cross-domain redirects
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Force HTTPS in production; allow HTTP in development
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.None
        : CookieSecurePolicy.Always;
    // Return 401 JSON instead of a login-page redirect for API consumers
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
});

// CORS — dev only; in production both services are behind the same reverse proxy
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevFrontend", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// Behind DigitalOcean's (or any) HTTPS proxy the app receives plain HTTP; trust X-Forwarded-Proto/For
// so OAuth redirect URIs and secure cookies use https. The proxy's addresses aren't fixed, so the
// known networks/proxies lists are cleared (the app is only reachable through the proxy).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseForwardedHeaders();

// Apply database migrations on startup, in every environment. Safe because the API runs as a
// single instance (live updates have no multi-instance backplane either).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("DevFrontend");
}

app.UseAuthentication();
app.UseAuthorization();
app.MapHub<GameHub>("/hubs/game");
// Health check for the hosting platform.
app.MapGet("/healthz", () => Results.Ok("ok")).AllowAnonymous();
app.MapControllers();

app.Run();

// Required for WebApplicationFactory in integration tests
public partial class Program { }
