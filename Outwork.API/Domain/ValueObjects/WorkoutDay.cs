namespace Outwork.API.Domain.ValueObjects;

public record WorkoutDay
{
    public int DayNumber { get; init; }
    public string Focus { get; init; } = string.Empty;
    public List<Exercise> Exercises { get; init; } = new();
}
