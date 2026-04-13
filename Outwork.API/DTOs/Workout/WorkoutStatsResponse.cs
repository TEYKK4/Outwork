namespace Outwork.API.DTOs.Workout;

public record WeeklyCount(DateOnly WeekStart, int Count);

public record WorkoutStatsResponse(
    int ThisWeek,
    int Streak,
    IReadOnlyList<WeeklyCount> WeeklyWorkouts);
