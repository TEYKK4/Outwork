using System.Text.Json;
using System.Text.RegularExpressions;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.API.Infrastructure.AI;

public class WorkoutResponseParser
{
    public WorkoutPlan Parse(string aiResponseJson)
    {
        var json = ExtractJson(aiResponseJson);
        WorkoutPlan? plan;
        try
        {
            plan = JsonSerializer.Deserialize<WorkoutPlan>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            throw new DomainException("Failed to parse workout plan from AI response.");
        }

        return plan ?? throw new DomainException("Failed to parse workout plan from AI response.");
    }

    private static string ExtractJson(string response)
    {
        var match = Regex.Match(response, @"```json?\s*([\s\S]*?)```");
        return match.Success ? match.Groups[1].Value.Trim() : response.Trim();
    }
}
