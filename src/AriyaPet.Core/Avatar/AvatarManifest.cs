using System.Collections.Generic;

namespace AriyaPet.Core.Avatar;

/// <summary>
/// Maps logical <see cref="AvatarState"/> values to PNG asset filenames
/// shipped under assets/ariya/. The current manifest mirrors the asset
/// names that already exist in the repository.
/// </summary>
public static class AvatarManifest
{
    public const string AssetDirectoryName = "ariya";

    public static readonly IReadOnlyDictionary<AvatarState, string> Assets =
        new Dictionary<AvatarState, string>
        {
            [AvatarState.Idle] = "idle.png",
            [AvatarState.Thinking] = "thinking.png",
            [AvatarState.ThinkingDeep] = "thinking.png",
            [AvatarState.Speaking] = "speak.png",
            [AvatarState.SpeakingPrepare] = "speak.png",
            [AvatarState.WebSearch] = "web_search.png",
            [AvatarState.Terminal] = "terminal.png",
            [AvatarState.ReadFile] = "read_file.png",
            [AvatarState.Annoyed] = "annoyed.png",
            [AvatarState.Error] = "error.png",
            [AvatarState.TaskSucceedHappy] = "task_succeed_happy.png",
            [AvatarState.Sleep] = "sleep.png",
        };

    public static string FileFor(AvatarState state) =>
        Assets.TryGetValue(state, out var f) ? f : "idle.png";
}
