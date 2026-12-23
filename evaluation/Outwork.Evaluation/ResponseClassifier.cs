using System.Runtime.CompilerServices;
using System.Text.Json;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Infrastructure.AI;

namespace Outwork.Evaluation;

// Finds the outcome of an answer by the steps of Appendix F.5. Parsing and the usability check are done by the
// application's own parser; only the reason of a failure is worked out here.
public static class ResponseClassifier
{
    private static readonly WorkoutResponseParser Parser = new();

    public static Classification Classify(string text)
    {
        var json = ExtractJson(null, text);
        var inCodeFence = json != text.Trim();

        if (!IsJson(json))
            return new Classification(Outcome.InvalidJson, false, inCodeFence, json, null);

        try
        {
            return new Classification(Outcome.Usable, true, inCodeFence, json, Parser.ParseGenerated(text));
        }
        catch (InvalidAiResponseException ex)
        {
            // the JSON is valid, so a JsonException here means that a value has another type than the plan expects
            var outcome = ex.InnerException is JsonException ? Outcome.TypeMismatch : Outcome.OtherStructure;
            return new Classification(outcome, true, inCodeFence, json, null);
        }
    }

    private static bool IsJson(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // The parser's private method, so that the code fence is removed by exactly the same code as in the application.
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "ExtractJson")]
    private static extern string ExtractJson(WorkoutResponseParser? parser, string response);
}
