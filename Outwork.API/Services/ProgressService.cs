using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Interfaces;
using Outwork.API.DTOs.Progress;
using Outwork.API.DTOs.Workout;

namespace Outwork.API.Services;

public class ProgressService
{
    private readonly IWeightEntryRepository _weightRepo;
    private readonly IWorkoutRepository _workoutRepo;

    public ProgressService(IWeightEntryRepository weightRepo, IWorkoutRepository workoutRepo)
    {
        _weightRepo = weightRepo;
        _workoutRepo = workoutRepo;
    }

    public async Task<List<WeightEntryResponse>> GetWeightLogAsync(Guid userId, CancellationToken ct = default)
    {
        var entries = await _weightRepo.GetByUserIdAsync(userId, ct);
        return entries.Select(MapToResponse).ToList();
    }

    public async Task<WeightEntryResponse> AddWeightEntryAsync(Guid userId, WeightEntryRequest request, CancellationToken ct = default)
    {
        var entry = new WeightEntry(userId, request.WeightKg, request.RecordedOn, request.Notes);
        var created = await _weightRepo.CreateAsync(entry, ct);
        return MapToResponse(created);
    }

    public async Task<ProgressStatsResponse> GetStatsAsync(Guid userId, CancellationToken ct = default)
    {
        var entries = await _weightRepo.GetByUserIdAsync(userId, ct);
        var workoutStats = await _workoutRepo.GetStatsAsync(userId, ct);

        float? startingWeight = entries.Count > 0 ? entries[0].WeightKg : null;
        float? currentWeight = entries.Count > 0 ? entries[^1].WeightKg : null;
        float? totalChange = startingWeight.HasValue && currentWeight.HasValue
            ? currentWeight.Value - startingWeight.Value
            : null;

        var weeklyWorkouts = workoutStats.Weekly
            .Select(w => new WeeklyCount(w.Week, w.Count))
            .ToList();

        return new ProgressStatsResponse(startingWeight, currentWeight, totalChange, weeklyWorkouts);
    }

    private static WeightEntryResponse MapToResponse(WeightEntry e)
        => new(e.Id, e.WeightKg, e.RecordedOn, e.Notes, e.CreatedAt);
}
