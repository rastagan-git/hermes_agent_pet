using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AriyaPet.App.Services;
using AriyaPet.Core.Avatar;
using AriyaPet.Core.Hermes;

namespace AriyaPet.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly AvatarStateMachine _stateMachine;
    private readonly HermesRunClient _runClient;
    private readonly HermesSseClient _sseClient;
    private readonly SettingsService _settings;

    private CancellationTokenSource? _runCts;
    private string? _activeRunId;
    private string _inputText = string.Empty;
    private string _bubbleText = string.Empty;
    private bool _isRunning;

    public MainViewModel(
        AvatarStateMachine stateMachine,
        HermesRunClient runClient,
        HermesSseClient sseClient,
        SettingsService settings)
    {
        _stateMachine = stateMachine;
        _runClient = runClient;
        _sseClient = sseClient;
        _settings = settings;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string InputText
    {
        get => _inputText;
        set => Set(ref _inputText, value);
    }

    public string BubbleText
    {
        get => _bubbleText;
        set => Set(ref _bubbleText, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set => Set(ref _isRunning, value);
    }

    public async Task SendAsync()
    {
        var input = (_inputText ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(input))
        {
            return;
        }

        if (IsRunning)
        {
            return;
        }

        _runCts?.Cancel();
        _runCts?.Dispose();
        _runCts = new CancellationTokenSource();
        var ct = _runCts.Token;

        try
        {
            IsRunning = true;
            BubbleText = string.Empty;
            InputText = string.Empty;
            _stateMachine.OnUserSubmit();

            var request = new RunRequest
            {
                Input = input,
                Instructions = _settings.Current.Instructions,
                Model = _settings.Current.Model,
                Stream = true,
            };

            var run = await _runClient.CreateRunAsync(request, ct);
            var runId = run?.ResolvedRunId;
            if (string.IsNullOrEmpty(runId))
            {
                _stateMachine.OnRunFailed("No run id returned");
                BubbleText = "Failed to start run.";
                return;
            }

            _activeRunId = runId;

            await foreach (var evt in _sseClient.StreamEventsAsync(runId, ct))
            {
                HandleEvent(evt);
            }
        }
        catch (OperationCanceledException)
        {
            _stateMachine.OnCancelled();
        }
        catch (Exception ex)
        {
            _stateMachine.OnRunFailed(ex.Message);
            BubbleText = $"Error: {ex.Message}";
        }
        finally
        {
            _activeRunId = null;
            IsRunning = false;
        }
    }

    public async Task StopAsync()
    {
        if (_runCts is { IsCancellationRequested: false })
        {
            var runId = _activeRunId;
            if (!string.IsNullOrWhiteSpace(runId))
            {
                try
                {
                    using var stopCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await _runClient.StopRunAsync(runId, stopCts.Token);
                }
                catch (Exception ex)
                {
                    BubbleText = $"Stop requested locally; server stop failed: {ex.Message}";
                }
            }

            _runCts.Cancel();
            _stateMachine.OnCancelled();
        }
    }

    private void HandleEvent(RunEvent evt)
    {
        var type = evt.ResolvedType ?? string.Empty;

        switch (type)
        {
            case "reasoning.available":
                _stateMachine.OnReasoningAvailable();
                break;

            case "tool.started":
                _stateMachine.OnToolStarted(evt.ResolvedToolName);
                break;

            case "tool.completed":
                _stateMachine.OnToolCompleted(evt.ToolErrored, evt.ErrorText);
                if (evt.ToolErrored && !string.IsNullOrEmpty(evt.ErrorText))
                {
                    BubbleText = $"Tool error: {evt.ErrorText}";
                }
                break;

            case "message.delta":
            {
                var delta = evt.ResolvedDelta ?? string.Empty;
                if (delta.Length > 0)
                {
                    BubbleText += delta;
                }
                _stateMachine.OnMessageDelta();
                break;
            }

            case "run.completed":
                _stateMachine.OnRunCompleted();
                break;

            case "run.failed":
                _stateMachine.OnRunFailed(evt.ErrorText);
                if (!string.IsNullOrEmpty(evt.ErrorText))
                {
                    BubbleText = $"Error: {evt.ErrorText}";
                }
                break;

            case "run.cancelled":
                _stateMachine.OnCancelled();
                break;
        }
    }

    public void Dispose()
    {
        _runCts?.Cancel();
        _runCts?.Dispose();
        _stateMachine.Dispose();
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
