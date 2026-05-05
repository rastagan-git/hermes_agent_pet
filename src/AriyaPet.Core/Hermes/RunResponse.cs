using System.Text.Json.Serialization;

namespace AriyaPet.Core.Hermes;

/// <summary>
/// Response from POST /v1/runs. Only the run id is required for the SSE stream.
/// </summary>
public sealed class RunResponse
{
    [JsonPropertyName("run_id")]
    public string? RunId { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    public string? ResolvedRunId => RunId ?? Id;
}
