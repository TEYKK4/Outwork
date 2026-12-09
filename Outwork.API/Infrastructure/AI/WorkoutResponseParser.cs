using System.Text.Json;
using System.Text.RegularExpressions;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Infrastructure.AI;

public class WorkoutResponseParser : IWorkoutResponseParser
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    // A markdown fence (```json, ```JSON or bare ```) around the payload, used only when the text is not raw JSON.
    private static readonly Regex Fence = new(@"```[a-zA-Z]*\s*([\s\S]*?)\s*```");

    public WorkoutPlan Parse(string planJson)
    {
        try
        {
            return Deserialize(planJson) ?? throw new DomainException("Failed to parse workout plan.");
        }
        catch (JsonException)
        {
            throw new DomainException("Failed to parse workout plan.");
        }
    }

    public WorkoutPlan ParseGenerated(string aiResponse)
    {
        WorkoutPlan? plan;
        try
        {
            plan = Deserialize(aiResponse);
        }
        catch (JsonException ex)
        {
            throw new InvalidAiResponseException("AI response is not valid JSON. Try again.", ex);
        }

        // Unknown fields are ignored and missing lists default to empty, so JSON in the wrong shape
        // would otherwise become an empty plan. Empty days are allowed: a refined plan may keep a day
        // the safety filter emptied, or the model may add a rest day.
        var usable = plan?.Days is { Count: > 0 } days
            && days.All(d => d?.Exercises is not null && d.Exercises.All(e => e is not null && !string.IsNullOrWhiteSpace(e.Name)))
            && days.Any(d => d.Exercises.Count > 0);
        if (!usable)
            throw new InvalidAiResponseException("AI response is not a usable workout plan. Try again.");

        return plan!;
    }

    private static WorkoutPlan? Deserialize(string text)
        => JsonSerializer.Deserialize<WorkoutPlan>(ExtractJson(text), Options);

    private static string ExtractJson(string response)
    {
        var trimmed = response.Trim();
        // Raw JSON (the normal case in JSON mode) is used as is, so a ``` inside a string value is not mistaken for a fence.
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
            return trimmed;

        var match = Fence.Match(trimmed);
        return match.Success ? match.Groups[1].Value.Trim() : trimmed;
    }
}
