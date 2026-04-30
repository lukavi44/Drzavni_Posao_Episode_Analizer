using EpisodeAnalyzer.Data;
using EpisodeAnalyzer.Services;

var connectionString = Environment.GetEnvironmentVariable("EPISODE_ANALYZER_CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine("Missing environment variable: EPISODE_ANALYZER_CONNECTION_STRING");
    return;
}

var database = new Database(connectionString);
var episodeRepository = new EpisodeRepository(database);

try
{
    if (args.Length > 0 && args[0].Equals("migrate", StringComparison.OrdinalIgnoreCase))
    {
        await database.EnsureSchemaAsync();
        Console.WriteLine("Migrations completed.");
        return;
    }

    if (args.Length > 0 && args[0].Equals("report", StringComparison.OrdinalIgnoreCase))
    {
        await database.EnsureSchemaAsync();
        await PrintReportAsync(args.Skip(1).ToArray(), episodeRepository);
        return;
    }

    if (args.Length == 0)
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run -- migrate");
        Console.WriteLine("  dotnet run -- report --episodeId <id>");
        Console.WriteLine("  dotnet run -- report --url <youtube-url>");
        Console.WriteLine("  dotnet run -- <youtube-url> [--reprocess]");
        return;
    }

    var youtubeUrl = args[0];
    var reprocess = args.Any(static a => a.Equals("--reprocess", StringComparison.OrdinalIgnoreCase));
    await database.EnsureSchemaAsync();

    var existingEpisode = await episodeRepository.GetLatestByYoutubeUrlAsync(youtubeUrl);
    if (existingEpisode is not null && !reprocess)
    {
        Console.WriteLine($"Episode already processed as #{existingEpisode.Id} ({existingEpisode.Title ?? "no title"}).");
        Console.WriteLine("Use --reprocess to process the same URL again.");
        return;
    }

    var openAiApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    if (string.IsNullOrWhiteSpace(openAiApiKey))
    {
        Console.WriteLine("Missing environment variable: OPENAI_API_KEY");
        return;
    }

    var flagRepository = new FlagRepository(database);
    var downloader = new VideoDownloaderService();
    var transcriber = new TranscriptionService(openAiApiKey);
    var flagDetector = new FlagDetectionService(flagRepository);

    Console.WriteLine("Starting episode pipeline...");
    string? title = null;
    try
    {
        title = await downloader.GetVideoTitleAsync(youtubeUrl);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Could not fetch title, continuing without it: {ex.Message}");
    }

    var audioFilePath = await downloader.DownloadAudioAsync(youtubeUrl);
    var transcript = await transcriber.TranscribeAsync(audioFilePath);

    var episodeId = await episodeRepository.InsertEpisodeAsync(youtubeUrl, title, transcript);
    var flags = await flagDetector.DetectFlagsAsync(transcript);
    await episodeRepository.SaveEpisodeFlagsAsync(episodeId, flags);

    Console.WriteLine($"Done. Episode #{episodeId} stored with {flags.Count} detected flags.");
}
catch (Exception ex)
{
    Console.WriteLine($"Pipeline failed: {ex.Message}");
}

static async Task PrintReportAsync(string[] reportArgs, EpisodeRepository episodeRepository)
{
    int? episodeId = null;
    string? youtubeUrl = null;

    for (var i = 0; i < reportArgs.Length; i++)
    {
        if (reportArgs[i].Equals("--episodeId", StringComparison.OrdinalIgnoreCase)
            && i + 1 < reportArgs.Length
            && int.TryParse(reportArgs[i + 1], out var parsedId))
        {
            episodeId = parsedId;
            i++;
            continue;
        }

        if (reportArgs[i].Equals("--url", StringComparison.OrdinalIgnoreCase) && i + 1 < reportArgs.Length)
        {
            youtubeUrl = reportArgs[i + 1];
            i++;
        }
    }

    if (episodeId is null && !string.IsNullOrWhiteSpace(youtubeUrl))
    {
        var latest = await episodeRepository.GetLatestByYoutubeUrlAsync(youtubeUrl);
        if (latest is null)
        {
            Console.WriteLine("No processed episode found for that URL.");
            return;
        }

        episodeId = latest.Id;
    }

    if (episodeId is null)
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run -- report --episodeId <id>");
        Console.WriteLine("  dotnet run -- report --url <youtube-url>");
        return;
    }

    var episode = await episodeRepository.GetByIdAsync(episodeId.Value);
    if (episode is null)
    {
        Console.WriteLine($"Episode #{episodeId.Value} not found.");
        return;
    }

    var items = await episodeRepository.GetFlagReportAsync(episodeId.Value);

    Console.WriteLine($"Report for Episode #{episode.Id}");
    Console.WriteLine($"Title: {episode.Title ?? "(unknown)"}");
    Console.WriteLine($"URL: {episode.YoutubeUrl}");
    Console.WriteLine();

    if (items.Count == 0)
    {
        Console.WriteLine("No flags detected for this episode.");
        return;
    }

    foreach (var item in items)
    {
        Console.WriteLine($"- {item.FlagName}: {item.OccurrenceCount} hit(s) | sample: {item.MatchedText}");
    }
}
