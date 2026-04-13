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

    public async Task<WorkoutStats> GetStatsAsync(Guid userId, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-90);
        var workoutDates = await _context.Workouts
            .Where(w => w.UserId == userId && w.GeneratedAt >= cutoff)
            .Select(w => w.GeneratedAt.Date)
            .ToListAsync(ct);

        var dateSet = workoutDates.ToHashSet();
        var now = DateTime.UtcNow;

        // Start of current week (Monday)
        var dayOfWeek = (int)now.DayOfWeek;
        var daysFromMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
        var startOfWeek = now.Date.AddDays(-daysFromMonday);

        var thisWeek = workoutDates.Count(d => d >= startOfWeek);

        // Streak: consecutive days going back from today
        var streak = 0;
        var date = now.Date;
        while (dateSet.Contains(date))
        {
            streak++;
            date = date.AddDays(-1);
        }

        // Weekly aggregation for last 12 weeks
        var weekly = new List<(DateOnly Week, int Count)>();
        for (var i = 11; i >= 0; i--)
        {
            var weekStart = startOfWeek.AddDays(-7 * i);
            var weekEnd = weekStart.AddDays(7);
            var count = workoutDates.Count(d => d >= weekStart && d < weekEnd);
            weekly.Add((DateOnly.FromDateTime(weekStart), count));
        }

        return new WorkoutStats(thisWeek, streak, weekly);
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
