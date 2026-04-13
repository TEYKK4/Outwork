using Microsoft.EntityFrameworkCore;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.AI;
using Outwork.API.Infrastructure.Auth;
using Outwork.API.Infrastructure.Data;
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
            })
            .AddEntityFrameworkStores<AppDbContext>();

        // Repositories
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IWorkoutRepository, WorkoutRepository>();
        services.AddScoped<IWeightEntryRepository, WeightEntryRepository>();

        // AI
        services.Configure<AiSettings>(config.GetSection("AI"));
        services.AddHttpClient<IAiWorkoutGenerator, AiWorkoutGenerator>();
        services.AddSingleton<PromptBuilder>();
        services.AddSingleton<WorkoutResponseParser>();
        services.AddSingleton<IWorkoutValidator, WorkoutSafetyValidator>();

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
