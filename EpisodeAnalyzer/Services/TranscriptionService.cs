using System.Net.Http.Headers;
using System.Text.Json;

namespace EpisodeAnalyzer.Services;

public sealed class TranscriptionService
{
    private readonly string _openAiApiKey;
    private readonly HttpClient _httpClient = new();
    private const int MaxRetries = 3;

    public TranscriptionService(string openAiApiKey)
    {
        _openAiApiKey = openAiApiKey;
    }

    public async Task<string> TranscribeAsync(string audioFilePath)
    {
        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                return await SendTranscriptionRequestAsync(audioFilePath);
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < MaxRetries)
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                Console.WriteLine($"Transient Whisper error on attempt {attempt}. Retrying in {delay.TotalSeconds:0}s...");
                await Task.Delay(delay);
            }
        }

        throw new InvalidOperationException("Whisper transcription failed after all retry attempts.");
    }

    private async Task<string> SendTranscriptionRequestAsync(string audioFilePath)
    {
        await using var audioStream = File.OpenRead(audioFilePath);

        using var form = new MultipartFormDataContent();
        using var audioContent = new StreamContent(audioStream);
        audioContent.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
        form.Add(audioContent, "file", Path.GetFileName(audioFilePath));
        form.Add(new StringContent("whisper-1"), "model");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _openAiApiKey);
        request.Content = form;

        using var response = await _httpClient.SendAsync(request);
        var payload = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Whisper API call failed: {response.StatusCode} - {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("text", out var textElement))
        {
            throw new InvalidOperationException("Whisper API response missing 'text' field.");
        }

        return textElement.GetString() ?? string.Empty;
    }

    private static bool IsTransient(Exception ex)
    {
        if (ex is HttpRequestException)
        {
            return true;
        }

        if (ex is InvalidOperationException ioe)
        {
            if (ioe.Message.Contains("insufficient_quota", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return ioe.Message.Contains("429", StringComparison.OrdinalIgnoreCase)
                   || ioe.Message.Contains("TooManyRequests", StringComparison.OrdinalIgnoreCase)
                   || ioe.Message.Contains("500", StringComparison.OrdinalIgnoreCase)
                   || ioe.Message.Contains("502", StringComparison.OrdinalIgnoreCase)
                   || ioe.Message.Contains("503", StringComparison.OrdinalIgnoreCase)
                   || ioe.Message.Contains("504", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}
