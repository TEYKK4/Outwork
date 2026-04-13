using Microsoft.EntityFrameworkCore;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.Data;

namespace Outwork.API.Infrastructure.Repositories;

public class WorkoutRepository : IWorkoutRepository
{
    private readonly AppDbContext _context;

    public WorkoutRepository(AppDbContext context) => _context = context;

    public async Task<List<Workout>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
        => await _context.Workouts
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.GeneratedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<Workout?> GetLatestWithFeedbackAsync(Guid userId, CancellationToken ct = default)
        => await _context.Workouts
            .Where(w => w.UserId == userId && w.Feedback != null)
            .OrderByDescending(w => w.GeneratedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<int> CountTodayAsync(Guid userId, CancellationToken ct = default)
    {
        var todayUtc = DateTime.UtcNow.Date;
        return await _context.Workouts
            .CountAsync(w => w.UserId == userId && w.GeneratedAt >= todayUtc, ct);
    }

    public async Task<Workout?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default)
        => await _context.Workouts
            .FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId, ct);

    public async Task CreateAsync(Workout workout, CancellationToken ct = default)
    {
        _context.Workouts.Add(workout);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Workout workout, CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);

    public async Task DeleteAsync(Workout workout, CancellationToken ct = default)
    {
        _context.Workouts.Remove(workout);
        await _context.SaveChangesAsync(ct);
    }
}
