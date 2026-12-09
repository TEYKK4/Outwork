using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.Settings;

namespace Outwork.API.Infrastructure.AI;

public class AiWorkoutGenerator : IAiWorkoutGenerator, IAsyncDisposable
{
    private readonly Client _client;
    private readonly PromptBuilder _promptBuilder;
    private readonly string _model;
    private readonly ILogger<AiWorkoutGenerator> _logger;

    public AiWorkoutGenerator(PromptBuilder promptBuilder,
        IOptions<AiSettings> settings, ILogger<AiWorkoutGenerator> logger)
    {
        _logger = logger;
        _client = new Client(apiKey: settings.Value.ApiKey,
            httpOptions: new HttpOptions { Timeout = settings.Value.TimeoutSeconds * 1000 });
        _promptBuilder = promptBuilder;
        _model = settings.Value.Model;
    }

    public async Task<(string planJson, string promptUsed)> GenerateAsync(
        UserProfile profile, FeedbackRating? previousFeedback,
        string? userMessage = null, string? basePlanJson = null,
        CancellationToken ct = default)
    {
        var prompt = _promptBuilder.Build(profile, previousFeedback, userMessage, basePlanJson);

        GenerateContentResponse response;
        try
        {
            response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt,
                config: new GenerateContentConfig { ResponseMimeType = "application/json" },
                cancellationToken: ct);
        }
        catch (ClientError ex) when (ex.StatusCode == 429)
        {
            throw new AiUnavailableException("AI rate limit reached. Try again in a minute.", ex);
        }
        catch (HttpRequestException ex) when (IsTransient(ex))
        {
            throw new AiUnavailableException("AI service is unavailable. Try again later.", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // HttpClient reports its own timeout as a cancellation the caller did not request.
            throw new AiUnavailableException("AI service timed out. Try again later.", ex);
        }

        // The provider refused the prompt itself (the user's message or health notes); retrying the same
        // text will not help, so this is the user's input to change (400), not a provider failure (502).
        var blockReason = response.PromptFeedback?.BlockReason;
        if (blockReason is not null && !blockReason.Equals(BlockedReason.BlockedReasonUnspecified))
        {
            _logger.LogWarning("AI blocked the prompt. BlockReason: {BlockReason}", blockReason);
            throw new DomainException(
                "The AI provider refused this request. Rephrase your message or health notes and try again.");
        }

        var content = response.Text;
        if (string.IsNullOrWhiteSpace(content))
        {
            _logger.LogWarning(
                "AI returned no text. BlockReason: {BlockReason}, FinishReason: {FinishReason}",
                response.PromptFeedback?.BlockReason,
                response.Candidates?.FirstOrDefault()?.FinishReason);
            throw new InvalidAiResponseException("AI returned an empty or blocked response. Try again.");
        }

        // A plan cut off by the token limit looks like invalid JSON later; log the reason to tell them apart.
        var finishReason = response.Candidates?.FirstOrDefault()?.FinishReason;
        if (finishReason is not null && !finishReason.Equals(FinishReason.Stop))
            _logger.LogWarning("AI finished with {FinishReason}; response length {Length}", finishReason, content.Length);

        // The caller checks that the text is a usable plan (IWorkoutResponseParser.ParseGenerated).

        return (content, prompt);
    }

    // Rate limits, timeouts, server errors and network failures are retryable.
    // Other 4xx (bad key, wrong model) are configuration errors and must surface as 500.
    private static bool IsTransient(HttpRequestException ex) => ex switch
    {
        ClientError ce => ce.StatusCode is 408 or 429,
        _ => true
    };

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}
