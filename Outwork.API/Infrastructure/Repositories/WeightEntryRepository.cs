using Microsoft.EntityFrameworkCore;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.Data;

namespace Outwork.API.Infrastructure.Repositories;

public class WeightEntryRepository : IWeightEntryRepository
{
    private readonly AppDbContext _context;

    public WeightEntryRepository(AppDbContext context) => _context = context;

    public async Task<List<WeightEntry>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => await _context.WeightEntries
            .Where(e => e.UserId == userId)
            .OrderBy(e => e.RecordedOn)
            .ToListAsync(ct);

    public async Task<WeightEntry> CreateAsync(WeightEntry entry, CancellationToken ct = default)
    {
        _context.WeightEntries.Add(entry);
        await _context.SaveChangesAsync(ct);
        return entry;
    }
}
