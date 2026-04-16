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

        var response = await _client.Models.GenerateContentAsync(
            model: _model,
            contents: prompt,
            config: new GenerateContentConfig { ResponseMimeType = "application/json" },
            cancellationToken: ct);

        var content = response.Text
            ?? throw new DomainException("Empty response from AI.");

        _parser.Parse(content);  // validate it parses

        return (content, prompt);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}
