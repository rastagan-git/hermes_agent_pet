using AriyaPet.Core.Avatar;

namespace AriyaPet.App.Rendering;

/// <summary>
/// Placeholder for a future Live2D renderer hosted in WebView2.
/// The MVP intentionally keeps SSE/auth/networking in C# services; WebView2
/// must only render the avatar and must not own Hermes Authorization headers.
/// </summary>
public sealed class WebView2AvatarRenderer : IAvatarRenderer
{
    public void Render(AvatarState state)
    {
        // Future Live2D implementation goes here.
    }
}
