using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;

namespace Outwork.API.Domain.Interfaces;

public interface IAiWorkoutGenerator
{
    Task<(string planJson, string promptUsed)> GenerateAsync(
        UserProfile profile, FeedbackRating? previousFeedback, CancellationToken ct = default);
}
