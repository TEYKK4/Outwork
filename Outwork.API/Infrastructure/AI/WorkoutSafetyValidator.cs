using System.Text.RegularExpressions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Infrastructure.AI;

public class WorkoutSafetyValidator : IWorkoutValidator
{
    private const RegexOptions IssueOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;

    // Issue patterns must start a word ("backache", "kneecap" and "lower-back" match), and the lookaheads
    // skip known unrelated words ("feedback", "backpack", "heartburn", "bottleneck", "wristwatch").
    // The synonym list is deliberately small; other medical terms are a known gap measured in the evaluation.
    // Negation is not understood: "no knee problems" still restricts knee exercises, which errs on the safe side.
    // Exercise terms are singular: a term matches its plural ("burpee" → "Burpees"), not the other way round.
    private static readonly (string Condition, Regex Issue, string[] Banned)[] Rules =
    [
        ("knee",     new(@"\bknee|\b(acl|mcl)\b|\bmenisc", IssueOptions),
                     ["squat", "lunge", "leg press", "jump", "box jump", "pistol"]),
        ("back",     new(@"\b(lower|upper)?back(?!pack|ground)|\bspin(e|al)\b|\blumbar", IssueOptions),
                     ["deadlift", "good morning", "barbell row", "hyperextension"]),
        ("shoulder", new(@"\bshoulder|\brotator cuff", IssueOptions),
                     ["overhead press", "military press", "shoulder press", "push press", "upright row",
                      "arnold press", "behind neck", "behind the neck"]),
        ("wrist",    new(@"\bwrist(?!watch|band)|\bcarpal tunnel", IssueOptions),
                     ["push-up", "press-up", "handstand", "planche", "front squat"]),
        ("heart",    new(@"\bheart(?!burn)|cardi(a|ac)\b|\barrhythmi|\bangina|\bafib\b|\batrial|\bpacemaker", IssueOptions),
                     ["sprint", "hiit", "burpee", "box jump", "tabata"]),
        ("neck",     new(@"\bneck(?!lace|tie)|\bcervical", IssueOptions),
                     ["shrug", "behind neck", "behind the neck", "wrestler", "neck bridge"]),
    ];

    public WorkoutPlan Validate(WorkoutPlan plan, string healthIssues)
    {
        if (string.IsNullOrWhiteSpace(healthIssues)) return plan;

        var banned = Rules
            .Where(rule => rule.Issue.IsMatch(healthIssues))
            .SelectMany(rule => rule.Banned)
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

    // Drops case, spaces, hyphens and apostrophes, so "Push Up", "Push-ups" and "Pushup" all compare as "pushup"
    // and "Wrestler's Bridge" contains "wrestler".
    private static string Normalize(string text)
        => string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
