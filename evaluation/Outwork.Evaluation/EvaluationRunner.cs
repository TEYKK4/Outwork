namespace Outwork.Evaluation;

public sealed class EvaluationRunner(ModelCaller caller, ResultStore store, string model, TimeSpan pause)
{
    // A lost connection or an outage would otherwise turn the whole rest of the run into "no answer".
    private const int MaxNoAnswersInARow = 3;

    public async Task RunAsync(IReadOnlyList<PlannedRequest> schedule, int? limit, CancellationToken ct)
    {
        var finished = await store.ReadAsync(ct);
        EnsureSameExperiment(schedule, finished);

        var done = finished.Select(r => r.Number).ToHashSet();
        var pending = schedule.Where(r => !done.Contains(r.Number)).Take(limit ?? int.MaxValue).ToList();
        Console.WriteLine($"{done.Count} of {schedule.Count} requests are done, sending {pending.Count}.");

        var noAnswers = 0;
        foreach (var request in pending)
        {
            var startedAt = DateTimeOffset.Now;
            var answer = await caller.CallAsync(request.Prompt, jsonMode: request.Variant == Variant.V1, ct);
            var result = ResultFactory.Create(request, startedAt, model, answer);
            await store.AppendAsync(result);
            Console.WriteLine($"{request.Number,3}  {request.Profile.Id,-4}  {request.Variant,-3}  {result.Outcome,-14}  "
                + $"{result.Seconds:F1} s, attempts: {result.Attempts.Count}");

            noAnswers = result.Outcome == Outcome.NoAnswer ? noAnswers + 1 : 0;
            if (noAnswers == MaxNoAnswersInARow)
                throw new RunStoppedException($"{MaxNoAnswersInARow} requests in a row got no answer. Check the connection.");
            if (request != pending[^1])
                await Task.Delay(pause, ct);
        }
    }

    // Continuing with another prompt or model would mix two experiments in one file.
    private void EnsureSameExperiment(IReadOnlyList<PlannedRequest> schedule, IEnumerable<RequestResult> finished)
    {
        var planned = schedule.ToDictionary(r => r.Number);
        foreach (var result in finished)
            if (result.Model != model || planned[result.Number].PromptHash != result.PromptHash)
                throw new RunStoppedException(
                    $"Request {result.Number} in the output directory was made with another prompt or model. Use a new directory.");
    }
}
