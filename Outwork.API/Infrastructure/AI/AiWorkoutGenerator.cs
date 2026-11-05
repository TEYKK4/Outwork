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
    private readonly WorkoutResponseParser _parser;
    private readonly string _model;
    private readonly ILogger<AiWorkoutGenerator> _logger;

    public AiWorkoutGenerator(PromptBuilder promptBuilder, WorkoutResponseParser parser,
        IOptions<AiSettings> settings, ILogger<AiWorkoutGenerator> logger)
    {
        _logger = logger;
        _client = new Client(apiKey: settings.Value.ApiKey);
        _promptBuilder = promptBuilder;
        _parser = parser;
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

        var content = response.Text;
        if (string.IsNullOrWhiteSpace(content))
        {
            _logger.LogWarning(
                "AI returned no text. BlockReason: {BlockReason}, FinishReason: {FinishReason}",
                response.PromptFeedback?.BlockReason,
                response.Candidates?.FirstOrDefault()?.FinishReason);
            throw new DomainException("AI returned an empty or blocked response.");
        }

        _parser.Parse(content);  // validate it parses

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
