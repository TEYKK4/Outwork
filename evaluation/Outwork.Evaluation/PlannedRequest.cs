using Outwork.API.Domain.Enums;

namespace Outwork.Evaluation;

// One request of the schedule. Part is "main" or "m9"; Repetition is 1 in the main part.
public record PlannedRequest(
    int Number, string Part, TestProfile Profile, Variant Variant, FeedbackRating? Feedback, int Repetition,
    string Prompt, string PromptHash);
