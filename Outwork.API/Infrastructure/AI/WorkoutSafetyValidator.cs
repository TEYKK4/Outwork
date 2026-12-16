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
    // The words of a term may stand apart and in any order ("overhead press" → "Seated Overhead Dumbbell Press").
    private static readonly (string Condition, Regex Issue, string[] Banned)[] Rules =
    [
        ("knee",     new(@"\bknee|\b(acl|mcl)\b|\bmenisc", IssueOptions),
                     ["squat", "lunge", "leg press", "jump", "box jump", "pistol"]),
        ("back",     new(@"\b(lower|upper)?back(?!pack|ground)|\bspin(e|al)\b|\blumbar", IssueOptions),
                     ["deadlift", "rdl", "good morning", "barbell row", "hyperextension", "back extension"]),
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

    private static readonly Regex NonWord = new(@"[^\p{L}\p{Nd}]+", RegexOptions.Compiled);

    public WorkoutPlan Validate(WorkoutPlan plan, string healthIssues)
    {
        if (string.IsNullOrWhiteSpace(healthIssues)) return plan;

        var banned = Rules
            .Where(rule => rule.Issue.IsMatch(healthIssues))
            .SelectMany(rule => rule.Banned)
            .ToHashSet();

        var safeDays = plan.Days.Select(day => day with
        {
            Exercises = day.Exercises
                .Where(e => !IsBanned(e.Name ?? string.Empty, banned))
                .ToList()
        }).ToList();

        return plan with { Days = safeDays };
    }

    private static bool IsBanned(string name, IEnumerable<string> banned)
    {
        var compactName = Normalize(name);
        var nameWords = NonWord.Split(name.ToLowerInvariant());

        return banned.Any(term =>
            // Short abbreviations are compared as whole words only: "rdl" is also inside "hurdle".
            (term.Length > 3 && compactName.Contains(Normalize(term)))
            || term.Split(' ').All(word => nameWords.Any(n => n == word || n == word + "s" || n == word + "es")));
    }

    // Drops case, spaces, hyphens and apostrophes, so "Push Up", "Push-ups" and "Pushup" all compare as "pushup"
    // and "Wrestler's Bridge" contains "wrestler".
    private static string Normalize(string text)
        => string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
