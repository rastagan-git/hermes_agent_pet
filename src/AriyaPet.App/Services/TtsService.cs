using System.Threading;
using System.Threading.Tasks;

namespace AriyaPet.App.Services;

/// <summary>
/// Disabled MVP placeholder for text-to-speech. Wire up to System.Speech,
/// Azure, or OpenAI TTS in a future iteration. <see cref="IsEnabled"/> is
/// false so the rest of the app can call SpeakAsync without effect.
/// </summary>
public sealed class TtsService
{
    public bool IsEnabled => false;

    public Task SpeakAsync(string text, CancellationToken ct = default) => Task.CompletedTask;

    public Task StopAsync() => Task.CompletedTask;
}
