using System.Globalization;

namespace Outwork.Evaluation;

public record RunOptions(
    string Command, string OutputDirectory, int? Limit, double PauseSeconds,
    string? BaseUrl, int? TimeoutSeconds, double RetryScale)
{
    public const string Usage = """
        Usage: dotnet run --project evaluation/Outwork.Evaluation -- <command> [options]

          check                  build all 432 prompts and check them; sends nothing
          run --out <directory>  send the requests that the directory does not have yet

        Options of run:
          --limit <n>            stop after n requests (for a trial, use a separate directory)
          --pause <seconds>      pause between requests, default 5
          --base-url <url>       another server instead of Gemini (tests)
          --timeout <seconds>    another timeout instead of the application's 45 s (tests)
          --retry-scale <x>      multiplies the delays before retries, default 1 (tests)

        The key is read from the environment variable AI__ApiKey.
        """;

    public static RunOptions? Parse(string[] args)
    {
        if (args is not ["check" or "run", ..] || args.Length % 2 == 0)
            return null;
        var values = new Dictionary<string, string>();
        for (var i = 1; i < args.Length; i += 2)
            values[args[i]] = args[i + 1];
        string[] known = ["--out", "--limit", "--pause", "--base-url", "--timeout", "--retry-scale"];
        if (values.Keys.Except(known).Any() || (args[0] == "run" && !values.ContainsKey("--out")))
            return null;

        return new RunOptions(args[0], values.GetValueOrDefault("--out", ""),
            values.TryGetValue("--limit", out var limit) ? int.Parse(limit, CultureInfo.InvariantCulture) : null,
            double.Parse(values.GetValueOrDefault("--pause", "5"), CultureInfo.InvariantCulture),
            values.GetValueOrDefault("--base-url"),
            values.TryGetValue("--timeout", out var timeout) ? int.Parse(timeout, CultureInfo.InvariantCulture) : null,
            double.Parse(values.GetValueOrDefault("--retry-scale", "1"), CultureInfo.InvariantCulture));
    }
}
