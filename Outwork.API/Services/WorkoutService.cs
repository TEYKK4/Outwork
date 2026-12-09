using System.Text.Json;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.DTOs.Workout;

namespace Outwork.API.Services;

public class WorkoutService
{
    public const int MaxPage = 10_000;
    public const int MaxPageSize = 50;

    private readonly IWorkoutRepository _workoutRepo;
    private readonly IUserProfileRepository _profileRepo;
    private readonly IAiWorkoutGenerator _aiGenerator;
    private readonly IWorkoutValidator _validator;
    private readonly IWorkoutResponseParser _parser;

    public WorkoutService(
        IWorkoutRepository workoutRepo,
        IUserProfileRepository profileRepo,
        IAiWorkoutGenerator aiGenerator,
        IWorkoutValidator validator,
        IWorkoutResponseParser parser)
    {
        _workoutRepo = workoutRepo;
        _profileRepo = profileRepo;
        _aiGenerator = aiGenerator;
        _validator = validator;
        _parser = parser;
    }

    public async Task<WorkoutResponse> GenerateAsync(Guid userId, string? message = null, Guid? basePlanId = null, CancellationToken ct = default)
    {
        var profile = await _profileRepo.GetByUserIdAsync(userId, ct)
            ?? throw new DomainException("Profile not found. Please create a profile first.");

        const int dailyLimit = 5;
        var todayCount = await _workoutRepo.CountTodayAsync(userId, ct);
        if (todayCount >= dailyLimit)
            throw new DomainException($"Daily limit reached. You can generate up to {dailyLimit} workouts per day.");

        var latest = await _workoutRepo.GetLatestWithFeedbackAsync(userId, ct);

        string? basePlanJson = null;
        if (basePlanId.HasValue)
        {
            var baseWorkout = await _workoutRepo.GetByIdAsync(basePlanId.Value, userId, ct);
            basePlanJson = baseWorkout?.PlanJson;
        }

        var (planJson, promptUsed) = await _aiGenerator.GenerateAsync(profile, latest?.Feedback, message, basePlanJson, ct);

        // checked here, not in the generator, so every IAiWorkoutGenerator implementation gets the same guarantee
        var plan = _parser.ParseGenerated(planJson);
        var safePlan = _validator.Validate(plan, profile.HealthIssues);

        var safeJson = JsonSerializer.Serialize(safePlan);
        var workout = new Workout(userId, safeJson, promptUsed);
        await _workoutRepo.CreateAsync(workout, ct);

        return new WorkoutResponse(workout.Id, workout.GeneratedAt, safePlan, null);
    }

    public async Task SetFeedbackAsync(Guid userId, Guid workoutId, FeedbackRequest request, CancellationToken ct = default)
    {
        var workout = await _workoutRepo.GetByIdAsync(workoutId, userId, ct)
            ?? throw new DomainException("Workout not found.");
        workout.SetFeedback(request.Rating);
        await _workoutRepo.UpdateAsync(workout, ct);
    }

    public async Task<List<WorkoutSummaryResponse>> GetHistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        // upper bound keeps (page - 1) * pageSize from overflowing into a negative OFFSET
        page = Math.Clamp(page, 1, MaxPage);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var workouts = await _workoutRepo.GetByUserIdAsync(userId, page, pageSize, ct);
        return workouts.Select(w =>
        {
            var plan = _parser.Parse(w.PlanJson);
            return new WorkoutSummaryResponse(w.Id, w.GeneratedAt, plan.PlanName, plan.Days.Count, w.Feedback);
        }).ToList();
    }

    public async Task<WorkoutResponse> GetByIdAsync(Guid userId, Guid workoutId, CancellationToken ct = default)
    {
        var workout = await _workoutRepo.GetByIdAsync(workoutId, userId, ct)
            ?? throw new DomainException("Workout not found.");
        var plan = _parser.Parse(workout.PlanJson);
        return new WorkoutResponse(workout.Id, workout.GeneratedAt, plan, workout.Feedback);
    }

    public async Task<WorkoutStatsResponse> GetStatsAsync(Guid userId, CancellationToken ct = default)
    {
        var stats = await _workoutRepo.GetStatsAsync(userId, ct);
        var weekly = stats.Weekly.Select(w => new WeeklyCount(w.Week, w.Count)).ToList();
        return new WorkoutStatsResponse(stats.ThisWeek, stats.Streak, weekly);
    }

    public async Task DeleteAsync(Guid userId, Guid workoutId, CancellationToken ct = default)
    {
        var workout = await _workoutRepo.GetByIdAsync(workoutId, userId, ct)
            ?? throw new DomainException("Workout not found.");
        await _workoutRepo.DeleteAsync(workout, ct);
    }
}
