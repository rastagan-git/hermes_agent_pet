using System.Text.Json.Serialization;

namespace AriyaPet.Core.Hermes;

/// <summary>
/// Request body for POST /v1/runs against a Hermes Runs API server.
/// </summary>
public sealed class RunRequest
{
    [JsonPropertyName("input")]
    public string Input { get; set; } = string.Empty;

    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = true;

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }
}
