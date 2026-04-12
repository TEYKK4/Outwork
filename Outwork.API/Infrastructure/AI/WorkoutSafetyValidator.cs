using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Infrastructure.AI;

public class WorkoutSafetyValidator : IWorkoutValidator
{
    private static readonly Dictionary<string, string[]> Restrictions = new()
    {
        ["knee"]     = ["squat", "lunge", "leg press", "jump", "box jump", "pistol"],
        ["back"]     = ["deadlift", "good morning", "barbell row", "hyperextension"],
        ["shoulder"] = ["overhead press", "military press", "upright row", "arnold press"],
        ["wrist"]    = ["push-up", "handstand", "planche", "front squat"],
        ["heart"]    = ["sprints", "hiit", "burpees", "box jumps", "tabata"],
        ["neck"]     = ["shrugs", "behind neck press", "wrestler bridge"],
    };

    public WorkoutPlan Validate(WorkoutPlan plan, string healthIssues)
    {
        if (string.IsNullOrWhiteSpace(healthIssues)) return plan;

        var issues = healthIssues.ToLower();
        var banned = Restrictions
            .Where(kvp => issues.Contains(kvp.Key))
            .SelectMany(kvp => kvp.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var safeDays = plan.Days.Select(day => day with
        {
            Exercises = day.Exercises
                .Where(e => !banned.Any(b => e.Name.Contains(b, StringComparison.OrdinalIgnoreCase)))
                .ToList()
        }).ToList();

        return plan with { Days = safeDays };
    }
}
