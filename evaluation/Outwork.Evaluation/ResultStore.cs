using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Outwork.Evaluation;

// results.jsonl gets one line per finished request, so an interrupted run continues from the next one.
// sessions.jsonl gets one line per start of the utility.
public sealed class ResultStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _results;
    private readonly string _sessions;

    public ResultStore(string directory)
    {
        Directory.CreateDirectory(directory);
        _results = Path.Combine(directory, "results.jsonl");
        _sessions = Path.Combine(directory, "sessions.jsonl");
    }

    public async Task<List<RequestResult>> ReadAsync(CancellationToken ct)
    {
        if (!File.Exists(_results))
            return [];
        var lines = await File.ReadAllLinesAsync(_results, ct);
        return lines.Select(line => JsonSerializer.Deserialize<RequestResult>(line, Options)!).ToList();
    }

    // Not cancellable: a finished request is paid for, so its line is always written to the end.
    public Task AppendAsync(RequestResult result)
        => File.AppendAllTextAsync(_results, JsonSerializer.Serialize(result, Options) + "\n");

    public Task AppendSessionAsync(object session)
        => File.AppendAllTextAsync(_sessions, JsonSerializer.Serialize(session, Options) + "\n");
}
