namespace Outwork.API.Domain.Interfaces;

public interface IGenerationAttemptLimiter
{
    // Records one AI generation attempt for the user and returns false when the daily allowance is used up.
    // Attempts count whether or not they end in a saved plan.
    bool TryRecordAttempt(Guid userId);
}
