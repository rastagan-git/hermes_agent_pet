using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AriyaPet.App.Models;

public sealed class ChatMessage : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private bool _isStreaming;
    private string? _audioPath;
    private string? _status;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Role { get; set; } = "assistant";

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;

    public string Text
    {
        get => _text;
        set => Set(ref _text, value);
    }

    public string? AttachmentSummary { get; set; }

    public bool IsStreaming
    {
        get => _isStreaming;
        set => Set(ref _isStreaming, value);
    }

    public string? AudioPath
    {
        get => _audioPath;
        set => Set(ref _audioPath, value);
    }

    public string? Status
    {
        get => _status;
        set => Set(ref _status, value);
    }

    public bool HasAudio => !string.IsNullOrWhiteSpace(AudioPath);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        if (name == nameof(AudioPath))
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasAudio)));
        }
    }
}
