using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AriyaPet.App.Services;

public sealed class SttService
{
    private readonly SettingsService _settings;
    private readonly SecretStore _secrets;
    private readonly LogService _log;
    private readonly HttpClient _http;

    public SttService(SettingsService settings, SecretStore secrets, LogService log)
    {
        _settings = settings;
        _secrets = secrets;
        _log = log;
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
    }

    public async Task<string> TranscribeFileAsync(string audioPath, CancellationToken ct)
    {
        if (!File.Exists(audioPath))
        {
            throw new FileNotFoundException("Audio file not found", audioPath);
        }

        var endpoint = _settings.Current.SttEndpoint;
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new InvalidOperationException("STT endpoint is not configured.");
        }

        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(audioPath);
        var fileContent = new StreamContent(fs);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(GuessAudioContentType(Path.GetExtension(audioPath)));
        form.Add(fileContent, "file", Path.GetFileName(audioPath));
        form.Add(new StringContent(_settings.Current.SttModel ?? "whisper-1"), "model");

        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint.Trim()) { Content = form };
        var apiKey = _secrets.LoadSttApiKey();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        _log.Info($"STT transcription started: {Path.GetFileName(audioPath)}");
        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"STT transcription failed: {(int)resp.StatusCode} {resp.ReasonPhrase} — {body}");
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            {
                var value = text.GetString() ?? string.Empty;
                _log.Info("STT transcription completed");
                return value.Trim();
            }
        }
        catch (JsonException)
        {
            // Some local endpoints return raw text; fall through.
        }

        _log.Info("STT transcription completed with raw text response");
        return body.Trim();
    }

    private static string GuessAudioContentType(string extension) => extension.ToLowerInvariant() switch
    {
        ".wav" => "audio/wav",
        ".mp3" => "audio/mpeg",
        ".m4a" => "audio/mp4",
        ".ogg" => "audio/ogg",
        ".opus" => "audio/ogg",
        ".webm" => "audio/webm",
        _ => "application/octet-stream",
    };
}
