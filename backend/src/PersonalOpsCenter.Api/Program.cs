using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PersonalOpsCenter.Api.Data;
using PersonalOpsCenter.Api.Data.Repositories.GuestSessions;
using PersonalOpsCenter.Api.Services.Auth.GuestSession;
using PersonalOpsCenter.Api.Services.Auth.GuestSession.Interfaces;
using PersonalOpsCenter.Api.Services.Auth.GuestToken;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Interfaces;
using PersonalOpsCenter.Api.Services.Auth.GuestToken.Options;

LoadDotEnv();

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
}
else if (!builder.Environment.IsEnvironment("Testing"))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection must be configured through environment variables or .env.");
}

builder.Services.AddScoped<IGuestSessionRepository, GuestSessionRepository>();
builder.Services.AddScoped<IGuestAuthService, GuestAuthService>();
builder.Services.AddSingleton<IGuestTokenService, GuestTokenService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<GuestSessionCleanupService>();
builder.Services.AddControllers();

builder.Services
    .AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "JWT issuer is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "JWT audience is required.")
    .Validate(
        options => Encoding.UTF8.GetByteCount(options.SigningKey) >= JwtOptions.MinimumSigningKeyLength,
        $"JWT signing key must be at least {JwtOptions.MinimumSigningKeyLength} bytes.")
    .ValidateOnStart();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>(
        (options, jwtOptions) =>
        {
            options.TokenValidationParameters = JwtTokenValidationParameters.Create(jwtOptions.Value);
        });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(GuestAuthorization.PolicyName, policy => policy.RequireRole(GuestAuthorization.Role));
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
    foreach (var proxyAddress in knownProxies)
    {
        if (!IPAddress.TryParse(proxyAddress, out var knownProxy))
        {
            throw new InvalidOperationException(
                $"ForwardedHeaders:KnownProxies contains an invalid IP address: {proxyAddress}.");
        }

        options.KnownProxies.Add(knownProxy);
    }
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(
        GuestRateLimit.PolicyName,
        httpContext =>
        {
            var clientAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            return RateLimitPartition.GetFixedWindowLimiter(
                clientAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = GuestRateLimit.PermitLimit,
                    Window = GuestRateLimit.Window,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        });
    options.OnRejected = static (context, _) =>
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan value)
            ? value
            : GuestRateLimit.Window;
        context.HttpContext.Response.Headers["Retry-After"] =
            Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        return ValueTask.CompletedTask;
    };
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static void LoadDotEnv()
{
    var configuredPath = Environment.GetEnvironmentVariable("DOTENV_PATH");
    if (!string.IsNullOrWhiteSpace(configuredPath))
    {
        var explicitPath = Path.GetFullPath(configuredPath);
        if (!File.Exists(explicitPath))
        {
            throw new FileNotFoundException("The configured DOTENV_PATH file was not found.", explicitPath);
        }

        Env.NoClobber().Load(explicitPath);
        return;
    }

    var searchRoots = new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
    foreach (var root in searchRoots)
    {
        var directory = new DirectoryInfo(root);
        while (directory is not null)
        {
            var candidatePath = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidatePath))
            {
                Env.NoClobber().Load(candidatePath);
                return;
            }

            directory = directory.Parent;
        }
    }
}

public partial class Program;
