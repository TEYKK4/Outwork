namespace Outwork.API.Domain.ValueObjects;

public record WorkoutPlan
{
    public string PlanName { get; init; } = string.Empty;
    public List<WorkoutDay> Days { get; init; } = new();
}
