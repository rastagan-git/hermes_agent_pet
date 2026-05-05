using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AriyaPet.Core.Hermes;

namespace AriyaPet.App.Services;

/// <summary>
/// Calls POST /v1/runs against a Hermes Runs API server. The server is expected
/// to be reachable via Tailscale at the configured base URL (e.g.
/// http://100.x.y.z:8642) with API_SERVER_KEY supplied as a bearer token.
/// </summary>
public sealed class HermesRunClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly SettingsService _settings;
    private readonly SecretStore _secrets;
    private readonly HttpClient _http;

    public HermesRunClient(SettingsService settings, SecretStore secrets)
    {
        _settings = settings;
        _secrets = secrets;
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30),
        };
    }

    public async Task<RunResponse?> CreateRunAsync(RunRequest request, CancellationToken ct)
    {
        var baseUrl = ResolveBaseUrl();
        if (baseUrl is null)
        {
            throw new InvalidOperationException("Hermes base URL is not configured. Open Settings and set it.");
        }

        var url = baseUrl.TrimEnd('/') + "/v1/runs";

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        AttachBearerToken(req, baseUrl);
        req.Content = JsonContent.Create(request, options: JsonOptions);

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (!resp.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"POST /v1/runs failed: {(int)resp.StatusCode} {resp.ReasonPhrase} — {body}");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        return JsonSerializer.Deserialize<RunResponse>(body);
    }

    public async Task StopRunAsync(string runId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            return;
        }

        var baseUrl = ResolveBaseUrl();
        if (baseUrl is null)
        {
            return;
        }

        var url = baseUrl.TrimEnd('/') + "/v1/runs/" + Uri.EscapeDataString(runId) + "/stop";
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        AttachBearerToken(req, baseUrl);

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new HttpRequestException($"POST /v1/runs/{runId}/stop failed: {(int)resp.StatusCode} {resp.ReasonPhrase} — {body}");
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
}
