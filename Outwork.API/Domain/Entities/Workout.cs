using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;

namespace Outwork.API.Domain.Entities;

public class Workout
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public DateTime GeneratedAt { get; private set; } = DateTime.UtcNow;
    public string PlanJson { get; private set; }
    public string PromptUsed { get; private set; }
    public FeedbackRating? Feedback { get; private set; }
    public DateTime? FeedbackAt { get; private set; }

    private Workout() { PlanJson = null!; PromptUsed = null!; }  // EF Core

    public Workout(Guid userId, string planJson, string promptUsed)
    {
        UserId = userId;
        PlanJson = planJson;
        PromptUsed = promptUsed;
    }

    public void SetFeedback(FeedbackRating rating)
    {
        if (Feedback.HasValue)
            throw new DomainException("Feedback already submitted for this workout.");
        Feedback = rating;
        FeedbackAt = DateTime.UtcNow;
    }
}
