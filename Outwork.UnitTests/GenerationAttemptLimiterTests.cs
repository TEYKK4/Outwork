using FluentAssertions;
using Outwork.API.Infrastructure.RateLimiting;

namespace Outwork.UnitTests;

public class GenerationAttemptLimiterTests
{
    private sealed class ManualTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly ManualTime _time = new(new DateTimeOffset(2026, 12, 10, 23, 0, 0, TimeSpan.Zero));

    [Fact]
    public void TryRecordAttempt_WithinLimit_ReturnsTrueThenFalse()
    {
        var limiter = new GenerationAttemptLimiter(2, _time);
        var user = Guid.NewGuid();

        limiter.TryRecordAttempt(user).Should().BeTrue();
        limiter.TryRecordAttempt(user).Should().BeTrue();
        limiter.TryRecordAttempt(user).Should().BeFalse();
    }

    [Fact]
    public void TryRecordAttempt_NextUtcDay_StartsAgain()
    {
        var limiter = new GenerationAttemptLimiter(1, _time);
        var user = Guid.NewGuid();
        limiter.TryRecordAttempt(user);
        limiter.TryRecordAttempt(user).Should().BeFalse();

        _time.Now = _time.Now.AddHours(2);   // past 00:00 UTC

        limiter.TryRecordAttempt(user).Should().BeTrue();
    }

    [Fact]
    public void TryRecordAttempt_CountsEachUserSeparately()
    {
        var limiter = new GenerationAttemptLimiter(1, _time);

        limiter.TryRecordAttempt(Guid.NewGuid()).Should().BeTrue();
        limiter.TryRecordAttempt(Guid.NewGuid()).Should().BeTrue();
    }

    [Fact]
    public void TryRecordAttempt_ConcurrentCalls_AllowExactlyTheLimit()
    {
        var limiter = new GenerationAttemptLimiter(30, _time);
        var user = Guid.NewGuid();

        var allowed = 0;
        Parallel.For(0, 200, _ => { if (limiter.TryRecordAttempt(user)) Interlocked.Increment(ref allowed); });

        allowed.Should().Be(30);
    }
}
