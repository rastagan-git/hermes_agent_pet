using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AriyaPet.Core.Hermes;

/// <summary>
/// Request body for POST /v1/runs against a Hermes Runs API server.
/// The Runs API accepts either a plain string input or an OpenAI-style
/// message array when image attachments are present.
/// </summary>
public sealed class RunRequest
{
    [JsonPropertyName("input")]
    public object Input { get; set; } = string.Empty;

    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = true;

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }
}

public sealed class RunInputMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";

    [JsonPropertyName("content")]
    public object Content { get; set; } = string.Empty;
}

public sealed class RunContentPart
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    [JsonPropertyName("image_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RunImageUrl? ImageUrl { get; set; }

    public static RunContentPart TextPart(string text) => new()
    {
        Type = "text",
        Text = text,
    };

    public static RunContentPart ImagePart(string dataUrl, string detail = "auto") => new()
    {
        Type = "image_url",
        ImageUrl = new RunImageUrl { Url = dataUrl, Detail = detail },
    };
}

public sealed class RunImageUrl
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("detail")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; set; }
}
