using System.Diagnostics;
using Google.GenAI;
using Google.GenAI.Types;

namespace Outwork.Evaluation;

// Calls the model through the same SDK as the application and keeps the time and the reason of every attempt.
public sealed class ModelCaller(Client client, string model, IReadOnlyList<TimeSpan> retryDelays)
{
    public async Task<ModelAnswer> CallAsync(string prompt, bool jsonMode, CancellationToken ct)
    {
        var config = jsonMode
            ? new GenerateContentConfig { ResponseMimeType = "application/json" }
            : new GenerateContentConfig();
        var attempts = new List<CallAttempt>();

        while (true)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var response = await client.Models.GenerateContentAsync(
                    model: model, contents: prompt, config: config, cancellationToken: ct);
                attempts.Add(new CallAttempt("answered", watch.Elapsed.TotalSeconds, null));
                return new ModelAnswer(response, attempts);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && ex is (HttpRequestException or OperationCanceledException))
            {
                attempts.Add(new CallAttempt(Reason(ex), watch.Elapsed.TotalSeconds, ex.Message));
            }

            if (attempts.Count > retryDelays.Count)
                return new ModelAnswer(null, attempts);
            await Task.Delay(retryDelays[attempts.Count - 1], ct);
        }
    }

    // Temporary errors are the same as in AiWorkoutGenerator; any other error stops the run.
    private static string Reason(Exception ex) => ex switch
    {
        // Gemini names the exceeded quota in the error text, e.g. "GenerateRequestsPerDayPerProjectPerModel-FreeTier"
        ClientError { StatusCode: 429 } when ex.Message.Contains("PerDay", StringComparison.OrdinalIgnoreCase)
            => throw new RunStoppedException("The daily quota of the API key is used up. Continue later.", ex),
        ClientError { StatusCode: 429 } => "rate_limit",
        ClientError { StatusCode: 408 } => "timeout",
        ClientError ce => throw new RunStoppedException($"The API refused the request ({ce.StatusCode}): {ce.Message}", ex),
        ServerError => "provider_error",
        OperationCanceledException => "timeout",
        _ => "network_error"
    };
}
