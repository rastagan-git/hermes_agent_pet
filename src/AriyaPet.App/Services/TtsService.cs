using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;

namespace AriyaPet.App.Services;

public sealed class TtsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly SettingsService _settings;
    private readonly SecretStore _secrets;
    private readonly LogService _log;
    private readonly HttpClient _http;
    private MediaPlayer? _player;

    public TtsService(SettingsService settings, SecretStore secrets, LogService log)
    {
        _settings = settings;
        _secrets = secrets;
        _log = log;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
    }

    public async Task<string> SynthesizeAsync(string text, CancellationToken ct)
    {
        var baseUrl = ResolveBaseUrl();
        if (baseUrl is null)
        {
            throw new InvalidOperationException("Hermes base URL is not configured. Open Settings and set it.");
        }

        var url = baseUrl.TrimEnd('/') + "/v1/audio/speech";
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        AttachBearerToken(req, baseUrl);
        req.Content = JsonContent.Create(new { text, format = "mp3" }, options: JsonOptions);

        _log.Info("TTS request started");
        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new HttpRequestException($"POST /v1/audio/speech failed: {(int)resp.StatusCode} {resp.ReasonPhrase} — {body}");
        }

        var bytes = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            throw new InvalidOperationException("TTS endpoint returned empty audio.");
        }

        var ext = ExtensionFromContentType(resp.Content.Headers.ContentType?.MediaType)
                  ?? ExtensionFromDisposition(resp.Content.Headers.ContentDisposition?.FileNameStar ?? resp.Content.Headers.ContentDisposition?.FileName)
                  ?? ".mp3";
        var path = Path.Combine(_settings.AudioDirectory, $"tts_{DateTime.Now:yyyyMMdd_HHmmssfff}{ext}");
        await File.WriteAllBytesAsync(path, bytes, ct).ConfigureAwait(false);
        _log.Info($"TTS audio cached: {path}");
        return path;
    }

    public Task PlayAsync(string audioPath)
    {
        if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
        {
            throw new FileNotFoundException("Audio file not found", audioPath);
        }

        Stop();
        var tcs = new TaskCompletionSource<object?>();
        _player = new MediaPlayer();
        _player.MediaEnded += (_, _) => tcs.TrySetResult(null);
        _player.MediaFailed += (_, e) => tcs.TrySetException(e.ErrorException ?? new InvalidOperationException("Audio playback failed"));
        _player.Open(new Uri(audioPath, UriKind.Absolute));
        _player.Play();
        return tcs.Task;
    }

    public void Stop()
    {
        try
        {
            _player?.Stop();
            _player?.Close();
        }
        catch
        {
            // ignore playback shutdown errors
        }
        finally
        {
            _player = null;
        }
    }

    private string? ResolveBaseUrl()
    {
        var u = _settings.Current.BaseUrl;
        return string.IsNullOrWhiteSpace(u) ? null : u.Trim();
    }

    private void AttachBearerToken(HttpRequestMessage req, string baseUrl)
    {
        var apiKey = _secrets.LoadApiKey();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            return;
        }

        if (RequiresApiKey(baseUrl))
        {
            throw new InvalidOperationException("API key is required for non-local Hermes API URLs. Open Settings and save the API key.");
        }
    }

    private static bool RequiresApiKey(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            return true;
        }

        return !uri.IsLoopback;
    }

    private static string? ExtensionFromContentType(string? contentType) => contentType?.ToLowerInvariant() switch
    {
        "audio/ogg" => ".ogg",
        "audio/opus" => ".ogg",
        "audio/mpeg" => ".mp3",
        "audio/mp3" => ".mp3",
        "audio/wav" => ".wav",
        "audio/x-wav" => ".wav",
        "audio/mp4" => ".m4a",
        "audio/aac" => ".aac",
        _ => null,
    };

    private static string? ExtensionFromDisposition(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        var clean = fileName.Trim('"');
        var ext = Path.GetExtension(clean);
        return string.IsNullOrWhiteSpace(ext) ? null : ext;
    }
}
