using System.Diagnostics;
using System.Text.RegularExpressions;

namespace EpisodeAnalyzer.Services;

public sealed class VideoDownloaderService
{
    public async Task<string?> GetVideoTitleAsync(string youtubeUrl)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "yt-dlp",
            Arguments = $"--no-download --no-playlist --print title \"{youtubeUrl}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = StartYtDlp(startInfo);
        var stdOut = await process.StandardOutput.ReadToEndAsync();
        var stdErr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"yt-dlp title lookup failed: {stdErr}");
        }

        return stdOut
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
    }

    public async Task<string> DownloadAudioAsync(string youtubeUrl)
    {
        var outputDirectory = Path.Combine(AppContext.BaseDirectory, "downloads");
        Directory.CreateDirectory(outputDirectory);

        var outputTemplate = Path.Combine(outputDirectory, "%(id)s.%(ext)s");
        var startInfo = new ProcessStartInfo
        {
            FileName = "yt-dlp",
            Arguments = $"--extract-audio --audio-format mp3 --print after_move:filepath -o \"{outputTemplate}\" \"{youtubeUrl}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (var process = StartYtDlp(startInfo))
        {
            var stdOut = await process.StandardOutput.ReadToEndAsync();
            var stdErr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"yt-dlp failed: {stdErr}");
            }

            var resolvedPath = ResolveOutputAudioPath(stdOut, outputDirectory);
            if (resolvedPath is null)
            {
                throw new InvalidOperationException($"No audio output found. yt-dlp output: {stdOut}");
            }

            return resolvedPath;
        }
    }

    private static Process StartYtDlp(ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start yt-dlp process.");
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException(
                "yt-dlp is not installed or not available in PATH. Install it and restart the terminal.");
        }
    }

    private static string? ResolveOutputAudioPath(string stdOut, string outputDirectory)
    {
        var outputLines = stdOut
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // yt-dlp --print after_move:filepath usually emits the full path on its own line.
        foreach (var line in outputLines.Reverse())
        {
            if (line.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && File.Exists(line))
            {
                return line;
            }
        }

        // Fallback when yt-dlp output format differs across versions/platforms.
        var files = Directory.GetFiles(outputDirectory, "*.mp3");
        if (files.Length > 0)
        {
            return files.OrderByDescending(File.GetCreationTimeUtc).First();
        }

        var pathMatch = Regex.Match(stdOut, @"([A-Za-z]:\\[^\r\n]+\.mp3)");
        if (pathMatch.Success && File.Exists(pathMatch.Value))
        {
            return pathMatch.Value;
        }

        return null;
    }
}
