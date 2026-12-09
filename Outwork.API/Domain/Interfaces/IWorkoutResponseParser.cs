using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Domain.Interfaces;

public interface IWorkoutResponseParser
{
    // Parses a stored plan. Throws DomainException when the JSON is not a plan.
    WorkoutPlan Parse(string planJson);

    // Parses a fresh AI response. Requires at least one day, no null days or exercises, a name on every
    // exercise and at least one exercise in the whole plan; empty days are allowed.
    // Throws InvalidAiResponseException when the response is not a usable plan.
    WorkoutPlan ParseGenerated(string aiResponse);
}
