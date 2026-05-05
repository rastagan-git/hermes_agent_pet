using System;
using System.Threading;
using System.Threading.Tasks;

namespace AriyaPet.App.Services;

/// <summary>
/// Disabled MVP placeholder for speech-to-text. Future implementations may
/// use Windows.Media.SpeechRecognition or Whisper. <see cref="IsEnabled"/>
/// is false so the input pipeline ignores microphone events.
/// </summary>
public sealed class SttService
{
    public bool IsEnabled => false;

    public event EventHandler<string>? TranscriptReady;

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task StopAsync() => Task.CompletedTask;

    private void RaiseTranscript(string text) => TranscriptReady?.Invoke(this, text);
}
