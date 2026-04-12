using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;

namespace Outwork.API.Domain.Interfaces;

public interface IWorkoutRepository
{
    Task<Workout?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default);
    Task<List<Workout>> GetByUserIdAsync(string userId, int page, int pageSize, CancellationToken ct = default);
    Task<Workout?> GetLatestWithFeedbackAsync(string userId, CancellationToken ct = default);
    Task CreateAsync(Workout workout, CancellationToken ct = default);
    Task UpdateAsync(Workout workout, CancellationToken ct = default);
    Task DeleteAsync(Workout workout, CancellationToken ct = default);
}
