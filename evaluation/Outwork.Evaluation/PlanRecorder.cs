using System.Text.Json;
using Outwork.API.Domain.ValueObjects;

namespace Outwork.Evaluation;

public static class PlanRecorder
{
    // plan is the plan before the filter; filtered is the plan after it, or null when the variant has no filter.
    public static List<RecordedDay> Record(WorkoutPlan plan, WorkoutPlan? filtered, string json)
    {
        using var document = JsonDocument.Parse(json);
        var rawDays = Property(document.RootElement, "days")!.Value;

        return plan.Days.Select((day, d) =>
        {
            var rawExercises = day.Exercises.Count > 0 ? Property(rawDays[d], "exercises") : null;
            return new RecordedDay(day.DayNumber, day.Exercises.Select((e, i) => new RecordedExercise(
                e.Name, e.Sets, e.Reps ?? string.Empty, e.RestSeconds,
                RestPresent: Property(rawExercises!.Value[i], "restSeconds") is not null,
                // the filter keeps the same objects, so identity tells apart two exercises with equal values
                RemovedByFilter: filtered is not null && !filtered.Days[d].Exercises.Any(kept => ReferenceEquals(kept, e))))
                .ToList());
        }).ToList();
    }

    // Names are compared like in the parser: without case, and the last one wins when a name is repeated.
    private static JsonElement? Property(JsonElement element, string name)
    {
        JsonElement? found = null;
        foreach (var property in element.EnumerateObject())
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                found = property.Value;
        return found;
    }
}
