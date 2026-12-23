using System.Diagnostics;

namespace Outwork.Evaluation;

public static class GitInfo
{
    public static string Commit(string directory) => Run(directory, "rev-parse HEAD");

    // Tracked files that differ from the commit; an empty list means the run uses exactly the committed code.
    public static string[] ChangedFiles(string directory)
        => Run(directory, "status --porcelain --untracked-files=no").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static string Run(string directory, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("git", arguments)
        {
            WorkingDirectory = directory, RedirectStandardOutput = true
        })!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output.TrimEnd() : throw new InvalidOperationException($"git {arguments} failed.");
    }
}
