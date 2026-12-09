using System.Collections.Concurrent;
using Outwork.API.Domain.Interfaces;

namespace Outwork.API.Infrastructure.RateLimiting;

// Counts AI generation attempts per user and UTC calendar day, the same day boundary as the saved-plan quota.
// Kept in memory: counters reset when the API restarts, which is enough for a single instance.
// One small entry per user who has generated at least once, kept for the life of the process;
// an old day is overwritten on the next attempt.
public class GenerationAttemptLimiter(int attemptsPerDay, TimeProvider time) : IGenerationAttemptLimiter
{
    private readonly ConcurrentDictionary<Guid, DayCount> _attempts = new();

    public bool TryRecordAttempt(Guid userId)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var entry = _attempts.AddOrUpdate(userId,
            _ => new DayCount(today, 1),
            (_, current) => current.Day == today ? current with { Count = current.Count + 1 } : new DayCount(today, 1));
        return entry.Count <= attemptsPerDay;
    }

    private sealed record DayCount(DateOnly Day, int Count);
}
