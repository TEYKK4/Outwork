using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Outwork.API.Extensions;
using Outwork.API.Infrastructure.Settings;
using Outwork.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction())
{
    var jwtSecret = builder.Configuration["JWT:Secret"];
    // reject the placeholders from .env.example ("change-me-…") and older examples ("change_me…"),
    // and keys shorter than the 256 bits HS256 needs (token signing would fail at the first login)
    if (string.IsNullOrWhiteSpace(jwtSecret)
        || jwtSecret.StartsWith("change_me", StringComparison.OrdinalIgnoreCase)
        || jwtSecret.StartsWith("change-me", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("JWT:Secret is not configured. Set a strong secret before deploying.");
    if (Encoding.UTF8.GetByteCount(jwtSecret) < 32)
        throw new InvalidOperationException("JWT:Secret is too short. Use at least 32 bytes (256 bits) for HS256.");
}

builder.Services.AddApplicationServices(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("JWT").Get<JwtSettings>()!;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ClockSkew = TimeSpan.Zero
        };
    });

// Trust X-Forwarded-For only from the reverse proxy's network (set in prod compose).
// When unset (dev, API port published), the header is ignored so clients can't spoof their IP.
var trustedProxyNetwork = builder.Configuration["ReverseProxy:TrustedNetwork"];
var useForwardedHeaders = !string.IsNullOrWhiteSpace(trustedProxyNetwork);
if (useForwardedHeaders)
{
    if (!System.Net.IPNetwork.TryParse(trustedProxyNetwork!.Trim(), out var network))
        throw new InvalidOperationException(
            $"ReverseProxy:TrustedNetwork '{trustedProxyNetwork}' is not a valid CIDR (e.g. 172.28.0.0/16).");
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
            | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
        o.KnownIPNetworks.Add(network);
        // read only the rightmost entry (appended by nginx); client-supplied entries to its left are ignored
        o.ForwardLimit = 1;
    });
}

builder.Services.AddRateLimiter(o =>
{
    // per client IP; a single global window would let 10 requests lock out every user
    var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitPerMinute", 10);
    o.AddPolicy<string>("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anon",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // anti-spam guard only: a short window per user; the daily caps (saved plans and AI attempts)
    // live in WorkoutService, because in-memory windows here are dropped when a user goes idle
    var generatePerMinute = builder.Configuration.GetValue("RateLimiting:GeneratePerMinute", 5);
    o.AddPolicy<string>("ai-generate", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "anon",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = generatePerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // same { "error": ... } shape as every other error, plus Retry-After when the limiter knows it
    o.OnRejected = async (rejected, ct) =>
    {
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            rejected.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        await rejected.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Too many requests. Please wait a minute and try again." }, ct);
    };
});

var corsOrigin = builder.Configuration["Cors:Origin"];
corsOrigin = string.IsNullOrWhiteSpace(corsOrigin)
    ? "http://localhost:5173"
    : corsOrigin.Trim().TrimEnd('/');

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigin).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
    {
        var message = ctx.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Invalid request.";
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new { error = message });
    })
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi(o => o.AddDocumentTransformer((doc, _, _) =>
{
    doc.Components ??= new Microsoft.OpenApi.OpenApiComponents();
    doc.Components.SecuritySchemes ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();
    doc.Components.SecuritySchemes["Bearer"] = new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };
    return Task.CompletedTask;
}));

var app = builder.Build();

// a fresh database (e.g. first docker compose up) has no schema until migrations run
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Outwork.API.Infrastructure.Data.AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o
        .WithTitle("Outwork API")
        .AddPreferredSecuritySchemes("Bearer")
    ).AllowAnonymous();
}
if (useForwardedHeaders)
    app.UseForwardedHeaders();
app.UseCors();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.Run();