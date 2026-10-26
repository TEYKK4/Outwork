using Google.GenAI;
using Google.GenAI.Types;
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

    public AiWorkoutGenerator(PromptBuilder promptBuilder, WorkoutResponseParser parser,
        IOptions<AiSettings> settings)
    {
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
        catch (ClientError ex) when (ex.Message.Contains("429") || ex.Message.Contains("RESOURCE_EXHAUSTED"))
        {
            throw new AiUnavailableException("AI rate limit reached. Try again in a minute.");
        }
        catch (Exception ex) when (ex is ClientError or ServerError)
        {
            throw new AiUnavailableException("AI service is unavailable. Try again later.");
        }

        var content = response.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text
            ?? throw new DomainException("AI returned an empty or blocked response.");

        _parser.Parse(content);  // validate it parses

        return (content, prompt);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}
