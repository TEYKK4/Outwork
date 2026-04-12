using Outwork.API.Domain.Enums;

namespace Outwork.API.DTOs.Workout;

public record WorkoutSummaryResponse(
    Guid Id,
    DateTime GeneratedAt,
    string PlanName,
    int DayCount,
    FeedbackRating? Feedback);
