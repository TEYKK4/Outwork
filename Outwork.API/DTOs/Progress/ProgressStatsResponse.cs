using Outwork.API.DTOs.Workout;

namespace Outwork.API.DTOs.Progress;

public record ProgressStatsResponse(
    float? StartingWeight,
    float? CurrentWeight,
    float? TotalChange,
    IReadOnlyList<WeeklyCount> WeeklyWorkouts);
