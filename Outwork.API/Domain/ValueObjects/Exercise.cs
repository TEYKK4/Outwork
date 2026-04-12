namespace Outwork.API.Domain.ValueObjects;

public record Exercise
{
    public string Name { get; init; } = string.Empty;
    public int Sets { get; init; }
    public string Reps { get; init; } = string.Empty;
    public int RestSeconds { get; init; }
    public string? Notes { get; init; }
}
