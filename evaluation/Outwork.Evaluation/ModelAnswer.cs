using Google.GenAI.Types;

namespace Outwork.Evaluation;

// Response is null when every attempt failed with a temporary error.
public record ModelAnswer(GenerateContentResponse? Response, IReadOnlyList<CallAttempt> Attempts);
