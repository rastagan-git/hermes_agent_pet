using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AriyaPet.Core.Hermes;

namespace AriyaPet.App.Services;

/// <summary>
/// Streams Server-Sent Events from GET /v1/runs/{id}/events using a plain
/// .NET HttpClient. WebView2 / browser EventSource is intentionally not used.
/// </summary>
public sealed class HermesSseClient
{
    private readonly SettingsService _settings;
    private readonly SecretStore _secrets;
    private readonly HttpClient _http;

    public HermesSseClient(SettingsService settings, SecretStore secrets)
    {
        _settings = settings;
        _secrets = secrets;
        _http = new HttpClient
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
    }

    public async IAsyncEnumerable<RunEvent> StreamEventsAsync(
        string runId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var baseUrl = _settings.Current.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Hermes base URL is not configured.");
        }

        var url = baseUrl.TrimEnd('/') + "/v1/runs/" + Uri.EscapeDataString(runId) + "/events";

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Accept.ParseAdd("text/event-stream");
        req.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

        AttachBearerToken(req, baseUrl);

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new HttpRequestException($"GET /v1/runs/{runId}/events failed: {(int)resp.StatusCode} {resp.ReasonPhrase} — {body}");
        }

        using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var data = new StringBuilder();

        while (!ct.IsCancellationRequested)
        {
            string? line;
            try
            {
                line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                yield break;
            }

            if (line is null) yield break;

            if (line.Length == 0)
            {
                if (data.Length > 0)
                {
                    var payload = data.ToString();
                    data.Clear();
                    var evt = TryParse(payload);
                    if (evt is not null) yield return evt;
                }
                continue;
            }

            if (line.StartsWith(":", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                var payload = line.Substring(5);
                if (payload.StartsWith(" ", StringComparison.Ordinal)) payload = payload.Substring(1);
                if (data.Length > 0) data.Append('\n');
                data.Append(payload);
            }
            // event:, id:, retry: fields are ignored for MVP
        }
    }

    private static RunEvent? TryParse(string payload)
    {
        if (payload == "[DONE]") return null;
        try
        {
            return JsonSerializer.Deserialize<RunEvent>(payload);
        }
        catch (JsonException)
        {
            return null;
        }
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
}
