using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Configuration;
using Outwork.API.Infrastructure.Settings;
using Outwork.Evaluation;

var options = RunOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(RunOptions.Usage);
    return 2;
}

var evaluation = FindEvaluationDirectory();
var schedule = Schedule.Build(
    ProfileReader.Read(Path.Combine(evaluation, "profiles_main.csv")),
    ProfileReader.Read(Path.Combine(evaluation, "profiles_m9.csv")));

if (options.Command == "check")
{
    foreach (var group in schedule.GroupBy(r => (r.Part, r.Variant, r.Feedback)).OrderBy(g => g.Key))
        Console.WriteLine($"{group.Key.Part,-4}  {group.Key.Variant,-3}  {group.Key.Feedback?.ToString() ?? "-",-8}  {group.Count()}");
    Console.WriteLine($"Total: {schedule.Count} requests, seed {Schedule.Seed}. Nothing was sent.");
    Console.WriteLine($"\nExample, V0 ({schedule.First(r => r.Variant == Variant.V0).Profile.Id}):\n");
    Console.WriteLine(schedule.First(r => r.Variant == Variant.V0).Prompt);
    return 0;
}

// the model and the timeout come from the application's settings, so both programs use the same ones
var settings = new ConfigurationBuilder()
    .AddJsonFile(Path.Combine(evaluation, "..", "Outwork.API", "appsettings.json"))
    .AddEnvironmentVariables()
    .Build()
    .GetSection("AI").Get<AiSettings>()!;
if (string.IsNullOrWhiteSpace(settings.ApiKey))
{
    Console.Error.WriteLine("The environment variable AI__ApiKey is not set.");
    return 2;
}

var timeoutSeconds = options.TimeoutSeconds ?? settings.TimeoutSeconds;
var httpOptions = new HttpOptions { Timeout = timeoutSeconds * 1000 };
if (options.BaseUrl is not null)
    httpOptions.BaseUrl = options.BaseUrl;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };

var store = new ResultStore(options.OutputDirectory);
await store.AppendSessionAsync(new
{
    StartedAt = DateTimeOffset.Now,
    Commit = GitInfo.Commit(evaluation),
    ChangedFiles = GitInfo.ChangedFiles(evaluation),
    settings.Model,
    TimeoutSeconds = timeoutSeconds,
    options.PauseSeconds,
    options.BaseUrl,
    Schedule.Seed,
    Dotnet = System.Environment.Version.ToString(),
    Os = System.Environment.OSVersion.ToString()
});

await using var client = new Client(apiKey: settings.ApiKey, httpOptions: httpOptions);
TimeSpan[] retryDelays = [.. new[] { 15, 30, 60 }.Select(s => TimeSpan.FromSeconds(s * options.RetryScale))];
var runner = new EvaluationRunner(new ModelCaller(client, settings.Model, retryDelays), store, settings.Model,
    TimeSpan.FromSeconds(options.PauseSeconds));
try
{
    await runner.RunAsync(schedule, options.Limit, stop.Token);
    return 0;
}
catch (RunStoppedException ex)
{
    Console.Error.WriteLine($"Stopped: {ex.Message}");
    return 1;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.Error.WriteLine("Stopped by the user. Run the same command to continue.");
    return 1;
}

static string FindEvaluationDirectory()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (System.IO.File.Exists(Path.Combine(dir.FullName, "profiles_main.csv")))
            return dir.FullName;
    throw new InvalidOperationException("The evaluation folder with the profiles was not found.");
}
