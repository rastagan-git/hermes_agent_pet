namespace AriyaPet.Core.Avatar;

/// <summary>
/// Logical avatar state. The renderer maps this to a concrete asset using
/// <see cref="AvatarManifest"/>.
/// </summary>
public enum AvatarState
{
    Idle,
    Thinking,
    ThinkingDeep,
    Speaking,
    SpeakingPrepare,
    WebSearch,
    Terminal,
    ReadFile,
    Annoyed,
    Error,
    TaskSucceedHappy,
    Sleep
}
