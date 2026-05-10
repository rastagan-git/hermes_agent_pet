using System;
using System.Globalization;
using System.IO;

namespace AriyaPet.App.Models;

public sealed class AttachmentItem
{
    public string Path { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public string Kind { get; init; } = "file";

    public string Display => $"{Name} · {FormatBytes(SizeBytes)}";

    public static AttachmentItem FromPath(string path)
    {
        var info = new FileInfo(path);
        var ext = info.Extension.ToLowerInvariant();
        return new AttachmentItem
        {
            Path = path,
            Name = info.Name,
            SizeBytes = info.Exists ? info.Length : 0,
            Kind = IsImageExtension(ext) ? "image" : IsTextExtension(ext) ? "text" : "file",
        };
    }

    public static bool IsImageExtension(string ext) => ext is ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif";

    public static bool IsTextExtension(string ext) => ext is
        ".txt" or ".md" or ".markdown" or ".cs" or ".xaml" or ".csproj" or
        ".json" or ".yaml" or ".yml" or ".xml" or ".html" or ".htm" or
        ".css" or ".js" or ".ts" or ".tsx" or ".jsx" or ".py" or ".sh" or
        ".ps1" or ".bat" or ".csv" or ".log" or ".ini" or ".toml" or
        ".sql" or ".java" or ".cpp" or ".c" or ".h" or ".hpp" or ".rs" or
        ".go" or ".php" or ".rb";

    private static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        var value = (double)Math.Max(bytes, 0);
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return string.Format(CultureInfo.InvariantCulture, "{0:0.#} {1}", value, units[unit]);
    }
}
