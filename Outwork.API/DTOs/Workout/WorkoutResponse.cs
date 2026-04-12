using Outwork.API.Domain.Enums;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.DTOs.Workout;

public record WorkoutResponse(
    Guid Id,
    DateTime GeneratedAt,
    WorkoutPlan Plan,
    FeedbackRating? Feedback);
