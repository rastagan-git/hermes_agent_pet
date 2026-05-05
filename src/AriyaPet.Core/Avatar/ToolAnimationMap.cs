using System;

namespace AriyaPet.Core.Avatar;

/// <summary>
/// Categorizes a tool name reported by the Hermes Runs API into one of the
/// avatar tooling states. Matching is case-insensitive substring matching;
/// since there is no generic tooling asset, unknown tool names fall back
/// to <see cref="AvatarState.Terminal"/> per the MVP spec.
/// </summary>
public static class ToolAnimationMap
{
    public static AvatarState Resolve(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            return AvatarState.Terminal;
        }

        var name = toolName.ToLowerInvariant();

        if (Contains(name, "web", "browser", "search", "url", "extract"))
        {
            return AvatarState.WebSearch;
        }

        if (Contains(name, "terminal", "shell", "cmd", "powershell", "bash"))
        {
            return AvatarState.Terminal;
        }

        if (Contains(name, "file", "read", "write", "document"))
        {
            return AvatarState.ReadFile;
        }

        if (Contains(name, "tts", "audio", "speech"))
        {
            return AvatarState.SpeakingPrepare;
        }

        return AvatarState.Terminal;
    }

    private static bool Contains(string haystack, params string[] needles)
    {
        foreach (var needle in needles)
        {
            if (haystack.Contains(needle, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
