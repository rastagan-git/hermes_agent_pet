using System.Collections.Generic;

namespace AriyaPet.Core.Avatar;

/// <summary>
/// Static priority table for deciding which state should be displayed
/// when multiple are eligible. Higher number wins.
/// Order: Error > Tooling > ThinkingDeep > Speaking > Thinking > Happy > Idle.
/// Sleep is the lowest, only entered after an explicit idle timeout.
/// </summary>
public static class StatePriority
{
    private static readonly IReadOnlyDictionary<AvatarState, int> Priorities =
        new Dictionary<AvatarState, int>
        {
            [AvatarState.Sleep] = 0,
            [AvatarState.Idle] = 1,
            [AvatarState.TaskSucceedHappy] = 2,
            [AvatarState.Thinking] = 3,
            [AvatarState.Speaking] = 4,
            [AvatarState.SpeakingPrepare] = 4,
            [AvatarState.ThinkingDeep] = 5,
            [AvatarState.WebSearch] = 6,
            [AvatarState.Terminal] = 6,
            [AvatarState.ReadFile] = 6,
            [AvatarState.Annoyed] = 7,
            [AvatarState.Error] = 8,
        };

    public static int For(AvatarState state) =>
        Priorities.TryGetValue(state, out var p) ? p : 0;

    public static bool IsTooling(AvatarState state) =>
        state is AvatarState.WebSearch or AvatarState.Terminal or AvatarState.ReadFile;

    public static bool CanInterrupt(AvatarState current, AvatarState candidate) =>
        For(candidate) >= For(current);
}
