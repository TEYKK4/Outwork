using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;

namespace Outwork.API.Domain.Interfaces;

public record WorkoutStats(int ThisWeek, int Streak, List<(DateOnly Week, int Count)> Weekly);

public interface IWorkoutRepository
{
    Task<Workout?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<List<Workout>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<Workout?> GetLatestWithFeedbackAsync(Guid userId, CancellationToken ct = default);
    Task<int> CountTodayAsync(Guid userId, CancellationToken ct = default);
    Task<WorkoutStats> GetStatsAsync(Guid userId, CancellationToken ct = default);
    Task CreateAsync(Workout workout, CancellationToken ct = default);
    Task UpdateAsync(Workout workout, CancellationToken ct = default);
    Task DeleteAsync(Workout workout, CancellationToken ct = default);
}
