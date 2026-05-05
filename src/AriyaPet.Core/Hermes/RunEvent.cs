using System.Text.Json;
using System.Text.Json.Serialization;

namespace AriyaPet.Core.Hermes;

/// <summary>
/// Loose envelope for an SSE event payload from /v1/runs/{id}/events.
/// The Hermes server uses a small set of event types: reasoning.available,
/// message.delta, tool.started, tool.completed, run.completed, run.failed,
/// run.cancelled. Unknown fields are tolerated.
/// </summary>
public sealed class RunEvent
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("event")]
    public string? Event { get; set; }

    [JsonPropertyName("run_id")]
    public string? RunId { get; set; }

    [JsonPropertyName("delta")]
    public string? Delta { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("error")]
    public JsonElement? Error { get; set; }

    /// <summary>
    /// Hermes currently emits tool as a string for Runs API tool progress
    /// events, while future versions may use an object. Keep this loose so a
    /// string payload like { "tool": "web_search" } does not make the whole
    /// event fail JSON deserialization.
    /// </summary>
    [JsonPropertyName("tool")]
    public JsonElement? Tool { get; set; }

    [JsonPropertyName("tool_name")]
    public string? ToolName { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    public string? ResolvedType => Type ?? Event;

    public string? ResolvedToolName => ResolveToolName() ?? ToolName ?? Name;

    public string? ResolvedDelta => Delta ?? Text ?? Content ?? Message;

    public bool ToolErrored => Error is { } error && error.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.String => IsTruthy(error.GetString()),
        _ => false,
    };

    public string? ErrorText => Error is not { } error ? null : error.ValueKind switch
    {
        JsonValueKind.String => error.GetString(),
        JsonValueKind.True => "tool reported an error",
        JsonValueKind.False => null,
        JsonValueKind.Object when error.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String => msg.GetString(),
        _ => error.GetRawText(),
    };

    private string? ResolveToolName()
    {
        if (Tool is not { } tool)
        {
            return null;
        }

        return tool.ValueKind switch
        {
            JsonValueKind.String => tool.GetString(),
            JsonValueKind.Object when tool.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String => name.GetString(),
            JsonValueKind.Object when tool.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String => id.GetString(),
            _ => null,
        };
    }

    private static bool IsTruthy(string? value) =>
        string.Equals(value, "true", System.StringComparison.OrdinalIgnoreCase) ||
        string.Equals(value, "error", System.StringComparison.OrdinalIgnoreCase) ||
        string.Equals(value, "failed", System.StringComparison.OrdinalIgnoreCase);
}
