using System.Text;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;

namespace Outwork.API.Infrastructure.AI;

public class PromptBuilder
{
    public string Build(UserProfile profile, FeedbackRating? previousFeedback)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a professional fitness coach. Create a workout plan.");
        sb.AppendLine();
        sb.AppendLine("User parameters:");
        sb.AppendLine($"- Height: {profile.Metrics.HeightCm} cm");
        sb.AppendLine($"- Weight: {profile.Metrics.WeightKg} kg");
        sb.AppendLine($"- Age: {profile.Metrics.Age}, Gender: {profile.Metrics.Gender}");
        sb.AppendLine($"- BMI: {profile.Metrics.Bmi:F1}");
        sb.AppendLine($"- Fitness level: {profile.Level}");
        sb.AppendLine($"- Goal: {profile.Goal}");
        sb.AppendLine($"- Equipment: {profile.AvailableEquipment}");

        if (!string.IsNullOrWhiteSpace(profile.HealthIssues))
            sb.AppendLine($"- Health restrictions: {profile.HealthIssues}");
        if (!string.IsNullOrWhiteSpace(profile.Notes))
            sb.AppendLine($"- Additional notes: {profile.Notes}");

        if (previousFeedback.HasValue)
        {
            sb.AppendLine();
            sb.AppendLine($"Previous workout feedback: {previousFeedback.Value}");
            sb.AppendLine("Adjust intensity accordingly.");
        }

        sb.AppendLine();
        sb.AppendLine("Return ONLY valid JSON matching this schema:");
        sb.AppendLine(GetJsonSchema());
        return sb.ToString();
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
