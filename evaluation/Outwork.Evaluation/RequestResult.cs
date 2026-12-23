namespace Outwork.Evaluation;

// One line of results.jsonl.
public record RequestResult
{
    public required int Number { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public required string Part { get; init; }
    public required string ProfileId { get; init; }
    public required Variant Variant { get; init; }
    public required string? Feedback { get; init; }
    public required int Repetition { get; init; }
    public required string PromptHash { get; init; }
    public required string Model { get; init; }
    public string? ModelVersion { get; init; }
    public required Outcome Outcome { get; init; }
    public bool ValidJson { get; init; }
    public bool InCodeFence { get; init; }
    public bool RejectedByFilter { get; init; }

    // Time of the call that gave the answer; null when there was none.
    public double? Seconds { get; init; }
    public required IReadOnlyList<CallAttempt> Attempts { get; init; }
    public string? FinishReason { get; init; }
    public string? BlockReason { get; init; }
    public int? PromptTokens { get; init; }
    public int? OutputTokens { get; init; }
    public int? ThoughtTokens { get; init; }
    public IReadOnlyList<RecordedDay>? Days { get; init; }
    public string? RawResponse { get; init; }
}
