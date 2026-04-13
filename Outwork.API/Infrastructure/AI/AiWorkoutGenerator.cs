using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Outwork.API.Domain.Entities;
using Outwork.API.Domain.Enums;
using Outwork.API.Domain.Exceptions;
using Outwork.API.Domain.Interfaces;
using Outwork.API.Infrastructure.Settings;

namespace Outwork.API.Infrastructure.AI;

public class AiWorkoutGenerator : IAiWorkoutGenerator
{
    private readonly HttpClient _httpClient;
    private readonly PromptBuilder _promptBuilder;
    private readonly WorkoutResponseParser _parser;
    private readonly IOptions<AiSettings> _settings;

    public AiWorkoutGenerator(HttpClient httpClient, PromptBuilder promptBuilder,
        WorkoutResponseParser parser, IOptions<AiSettings> settings)
    {
        _httpClient = httpClient;
        _promptBuilder = promptBuilder;
        _parser = parser;
        _settings = settings;
    }

    public async Task<(string planJson, string promptUsed)> GenerateAsync(
        UserProfile profile, FeedbackRating? previousFeedback,
        string? userMessage = null, string? basePlanJson = null,
        CancellationToken ct = default)
    {
        var prompt = _promptBuilder.Build(profile, previousFeedback, userMessage, basePlanJson);

        var request = BuildRequest(prompt);
        _httpClient.DefaultRequestHeaders.Clear();
        AddAuthHeaders();

        var response = await _httpClient.PostAsJsonAsync(_settings.Value.Endpoint, request, ct);
        response.EnsureSuccessStatusCode();

        var content = await ExtractContentFromResponse(response, ct);
        _parser.Parse(content);  // validate it parses

        return (content, prompt);
    }

    private object BuildRequest(string prompt) => new
    {
        model = _settings.Value.Model,
        max_tokens = 2048,
        messages = new[] { new { role = "user", content = prompt } }
    };

    private void AddAuthHeaders()
    {
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _settings.Value.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private static async Task<string> ExtractContentFromResponse(HttpResponseMessage response, CancellationToken ct)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return doc.RootElement
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString() ?? throw new DomainException("Empty response from AI.");
    }
}
