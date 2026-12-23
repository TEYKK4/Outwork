namespace Outwork.Evaluation;

// RestPresent: the answer contains restSeconds. A missing field becomes 0 when parsed, and 0 s is a legal value.
// RemovedByFilter is always false for V0 and V0S, which have no filter.
public record RecordedExercise(
    string Name, int Sets, string Reps, int RestSeconds, bool RestPresent, bool RemovedByFilter);
