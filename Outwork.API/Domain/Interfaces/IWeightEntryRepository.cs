using Outwork.API.Domain.Entities;

namespace Outwork.API.Domain.Interfaces;

public interface IWeightEntryRepository
{
    Task<List<WeightEntry>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<WeightEntry> CreateAsync(WeightEntry entry, CancellationToken ct = default);
}
