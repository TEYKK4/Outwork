using Microsoft.EntityFrameworkCore;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.AI;
using Outwork.API.Infrastructure.Auth;
using Outwork.API.Infrastructure.Data;
using Outwork.API.Infrastructure.RateLimiting;
using Outwork.API.Infrastructure.Repositories;
using Outwork.API.Infrastructure.Settings;
using Outwork.API.Services;

namespace Outwork.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services,
        IConfiguration config)
    {
        // Database (EF Core 10 + PostgreSQL)
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(config.GetConnectionString("Default")));

        // Identity
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                // matches the 8–128 limit on the request DTOs; character classes keep Identity defaults
                o.Password.RequiredLength = 8;
            })
            .AddEntityFrameworkStores<AppDbContext>();

        // Repositories
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IWorkoutRepository, WorkoutRepository>();
        services.AddScoped<IWeightEntryRepository, WeightEntryRepository>();

        // AI
        services.Configure<AiSettings>(config.GetSection("AI"));
        services.AddSingleton<IAiWorkoutGenerator, AiWorkoutGenerator>();
        services.AddSingleton<PromptBuilder>();
        services.AddSingleton<IWorkoutResponseParser, WorkoutResponseParser>();
        services.AddSingleton<IWorkoutValidator, WorkoutSafetyValidator>();
        // every attempt counts, including ones that end in 502/503 and do not use the saved-plan quota
        services.AddSingleton<IGenerationAttemptLimiter>(_ => new GenerationAttemptLimiter(
            config.GetValue("RateLimiting:GenerateAttemptsPerDay", 30), TimeProvider.System));

        // Services
        services.AddScoped<AuthService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<WorkoutService>();
        services.AddScoped<ProgressService>();

        // Auth
        services.Configure<JwtSettings>(config.GetSection("JWT"));
        services.AddSingleton<JwtTokenGenerator>();

        return services;
    }
}
