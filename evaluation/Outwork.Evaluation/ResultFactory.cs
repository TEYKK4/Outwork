using Google.GenAI.Types;
using Outwork.API.Infrastructure.AI;

namespace Outwork.Evaluation;

public static class ResultFactory
{
    private static readonly WorkoutSafetyValidator Filter = new();

    public static RequestResult Create(PlannedRequest request, DateTimeOffset startedAt, string model, ModelAnswer answer)
    {
        var response = answer.Response;
        var result = new RequestResult
        {
            Number = request.Number,
            StartedAt = startedAt,
            Part = request.Part,
            ProfileId = request.Profile.Id,
            Variant = request.Variant,
            Feedback = request.Feedback?.ToString(),
            Repetition = request.Repetition,
            PromptHash = request.PromptHash,
            Model = model,
            Outcome = Outcome.NoAnswer,
            Attempts = answer.Attempts
        };
        if (response is null)
            return result;

        result = result with
        {
            ModelVersion = response.ModelVersion,
            Seconds = answer.Attempts[^1].Seconds,
            FinishReason = response.Candidates?.FirstOrDefault()?.FinishReason?.ToString(),
            PromptTokens = response.UsageMetadata?.PromptTokenCount,
            OutputTokens = response.UsageMetadata?.CandidatesTokenCount,
            ThoughtTokens = response.UsageMetadata?.ThoughtsTokenCount,
            RawResponse = response.Text
        };

        // the same order of checks as in AiWorkoutGenerator
        var blockReason = response.PromptFeedback?.BlockReason;
        if (blockReason is not null && !blockReason.Equals(BlockedReason.BlockedReasonUnspecified))
            return result with { Outcome = Outcome.Blocked, BlockReason = blockReason.ToString() };
        if (string.IsNullOrWhiteSpace(result.RawResponse))
            return result with { Outcome = Outcome.Empty };

        var classified = ResponseClassifier.Classify(result.RawResponse);
        result = result with
        {
            Outcome = classified.Outcome,
            ValidJson = classified.ValidJson,
            InCodeFence = classified.InCodeFence
        };
        if (classified.Plan is null)
            return result;

        var filtered = request.Variant == Variant.V1
            ? Filter.Validate(classified.Plan, request.Profile.Profile.HealthIssues)
            : null;
        return result with
        {
            Days = PlanRecorder.Record(classified.Plan, filtered, classified.Json!),
            // the rule of WorkoutService: a plan without exercises is not saved
            RejectedByFilter = filtered is not null && filtered.Days.All(d => d.Exercises.Count == 0)
        };
    }
}
