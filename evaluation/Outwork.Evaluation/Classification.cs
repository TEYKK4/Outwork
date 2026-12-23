using Outwork.API.Domain.ValueObjects;

namespace Outwork.Evaluation;

// Plan is set only for a usable answer; Json is the text the parser works with, after removing a code fence.
public record Classification(Outcome Outcome, bool ValidJson, bool InCodeFence, string? Json, WorkoutPlan? Plan);
