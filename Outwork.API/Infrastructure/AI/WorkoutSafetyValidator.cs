using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Infrastructure.AI;

public class WorkoutSafetyValidator : IWorkoutValidator
{
    // Terms are singular: a term matches its plural ("burpee" → "Burpees"), not the other way round.
    private static readonly Dictionary<string, string[]> Restrictions = new()
    {
        ["knee"]     = ["squat", "lunge", "leg press", "jump", "box jump", "pistol"],
        ["back"]     = ["deadlift", "good morning", "barbell row", "hyperextension"],
        ["shoulder"] = ["overhead press", "military press", "upright row", "arnold press"],
        ["wrist"]    = ["push-up", "handstand", "planche", "front squat"],
        ["heart"]    = ["sprint", "hiit", "burpee", "box jump", "tabata"],
        ["neck"]     = ["shrug", "behind neck press", "wrestler bridge"],
    };

    public WorkoutPlan Validate(WorkoutPlan plan, string healthIssues)
    {
        if (string.IsNullOrWhiteSpace(healthIssues)) return plan;

        var issues = healthIssues.ToLowerInvariant();
        var banned = Restrictions
            .Where(kvp => issues.Contains(kvp.Key))
            .SelectMany(kvp => kvp.Value)
            .Select(Normalize)
            .ToHashSet();

        var safeDays = plan.Days.Select(day => day with
        {
            Exercises = day.Exercises
                .Where(e => !banned.Any(b => Normalize(e.Name ?? string.Empty).Contains(b)))
                .ToList()
        }).ToList();

        return plan with { Days = safeDays };
    }

    // Drops case, spaces and hyphens so "Push Up", "Push-ups" and "Pushup" all compare as "pushup".
    private static string Normalize(string text)
        => string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
