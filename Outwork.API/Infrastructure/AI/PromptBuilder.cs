using System.Globalization;
using System.Text;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;

namespace Outwork.API.Infrastructure.AI;

public class PromptBuilder
{
    public string Build(UserProfile profile, FeedbackRating? previousFeedback,
        string? userMessage = null, string? basePlanJson = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a professional fitness coach. Create a workout plan.");
        sb.AppendLine();
        sb.AppendLine("User parameters:");
        sb.AppendLine($"- Height: {profile.Metrics.HeightCm} cm");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- Weight: {profile.Metrics.WeightKg} kg");
        sb.AppendLine($"- Age: {profile.Metrics.Age}, Gender: {profile.Metrics.Gender}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- BMI: {profile.Metrics.Bmi:F1}");
        sb.AppendLine($"- Fitness level: {profile.Level}");
        sb.AppendLine($"- Goal: {profile.Goal}");
        sb.AppendLine($"- Equipment: {profile.AvailableEquipment}");
        if (profile.WorkoutsPerWeek > 0)
            sb.AppendLine($"- Workouts per week: {profile.WorkoutsPerWeek}");

        if (!string.IsNullOrWhiteSpace(profile.HealthIssues))
            sb.AppendLine($"- Health restrictions: {profile.HealthIssues}");
        if (!string.IsNullOrWhiteSpace(profile.Notes))
            sb.AppendLine($"- Additional notes: {profile.Notes}");

        if (previousFeedback.HasValue && basePlanJson is null)
        {
            sb.AppendLine();
            sb.AppendLine($"Previous workout feedback: {previousFeedback.Value}");
            sb.AppendLine("Adjust intensity accordingly.");
        }

        if (!string.IsNullOrWhiteSpace(basePlanJson))
        {
            sb.AppendLine();
            sb.AppendLine("Here is the current workout plan (JSON):");
            sb.AppendLine(basePlanJson);
            sb.AppendLine();
            sb.AppendLine($"The user wants to modify it: {userMessage ?? "Please improve the plan."}");
            sb.AppendLine("Return the full modified plan as JSON, keeping unchanged parts intact.");
        }
        else if (!string.IsNullOrWhiteSpace(userMessage))
        {
            sb.AppendLine();
            sb.AppendLine($"User request: {userMessage}");
        }

        sb.AppendLine();
        sb.AppendLine("Return ONLY valid JSON matching this schema:");
        sb.AppendLine(GetJsonSchema());
        // the same prompt on every machine: AppendLine uses the line ending of the operating system
        return sb.ToString().ReplaceLineEndings("\n");
    }

    private static string GetJsonSchema() => """
        {
          "planName": "string",
          "days": [
            {
              "dayNumber": 1,
              "focus": "Chest & Triceps",
              "exercises": [
                { "name": "Bench Press", "sets": 4, "reps": "8-10", "restSeconds": 90, "notes": "..." }
              ]
            }
          ]
        }
        """;
}
