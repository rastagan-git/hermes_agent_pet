using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AriyaPet.App.Models;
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
    private readonly TtsService _tts;
    private readonly SttService _stt;
    private readonly HistoryService _history;
    private readonly LogService _log;

    private CancellationTokenSource? _runCts;
    private string? _activeRunId;
    private ChatMessage? _activeAssistantMessage;
    private ChatMessage? _lastAssistantMessage;
    private string _inputText = string.Empty;
    private string _bubbleText = string.Empty;
    private string _statusText = "待命";
    private bool _isRunning;
    private bool _isTranscribing;

    public MainViewModel(
        AvatarStateMachine stateMachine,
        HermesRunClient runClient,
        HermesSseClient sseClient,
        SettingsService settings,
        TtsService tts,
        SttService stt,
        HistoryService history,
        LogService log)
    {
        _stateMachine = stateMachine;
        _runClient = runClient;
        _sseClient = sseClient;
        _settings = settings;
        _tts = tts;
        _stt = stt;
        _history = history;
        _log = log;

        foreach (var message in _history.LoadRecent(40))
        {
            Messages.Add(message);
            if (message.Role == "assistant") _lastAssistantMessage = message;
        }
        _log.Info("AriyaPet started");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public ObservableCollection<AttachmentItem> Attachments { get; } = new();

    public string InputText
    {
        get => _inputText;
        set
        {
            if (Set(ref _inputText, value))
            {
                OnPropertyChanged(nameof(CanSend));
            }
        }
    }

    public string BubbleText
    {
        get => _bubbleText;
        set => Set(ref _bubbleText, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => Set(ref _statusText, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (Set(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(CanSend));
            }
        }
    }

    public bool IsTranscribing
    {
        get => _isTranscribing;
        private set => Set(ref _isTranscribing, value);
    }

    public bool CanSend => !IsRunning && (!string.IsNullOrWhiteSpace(InputText) || Attachments.Count > 0);

    public string HistoryPath => _history.HistoryPath;

    public string LogPath => _log.LogPath;

    public void AddAttachments(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) continue;
            if (Attachments.Any(a => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
            try
            {
                Attachments.Add(AttachmentItem.FromPath(path));
            }
            catch (Exception ex)
            {
                _log.Error($"Failed to attach file: {path}", ex);
            }
        }
        StatusText = Attachments.Count == 0 ? "待命" : $"已附加 {Attachments.Count} 个文件";
        OnPropertyChanged(nameof(CanSend));
    }

    public void ClearAttachments()
    {
        Attachments.Clear();
        StatusText = "附件已清空";
        OnPropertyChanged(nameof(CanSend));
    }

    public async Task SendAsync()
    {
        var input = (InputText ?? string.Empty).Trim();
        var attachments = Attachments.ToList();
        if (string.IsNullOrEmpty(input) && attachments.Count == 0)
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
        ChatMessage? assistant = null;

        try
        {
            IsRunning = true;
            StatusText = "发送中…";
            BubbleText = string.Empty;
            InputText = string.Empty;
            Attachments.Clear();
            OnPropertyChanged(nameof(CanSend));
            _stateMachine.OnUserSubmit();

            var attachmentSummary = BuildAttachmentSummary(attachments);
            var userMessage = new ChatMessage
            {
                Role = "user",
                Text = string.IsNullOrWhiteSpace(input) ? "[附件]" : input,
                AttachmentSummary = attachmentSummary,
                Timestamp = DateTimeOffset.Now,
            };
            Messages.Add(userMessage);
            _history.Append(userMessage);

            assistant = new ChatMessage
            {
                Role = "assistant",
                Text = string.Empty,
                Status = "思考中…",
                IsStreaming = true,
                Timestamp = DateTimeOffset.Now,
            };
            _activeAssistantMessage = assistant;
            Messages.Add(assistant);

            var request = new RunRequest
            {
                Input = BuildRunInput(input, attachments),
                Instructions = _settings.Current.Instructions,
                Model = _settings.Current.Model,
                Stream = true,
            };

            _log.Info($"Run submit: text={input.Length} chars, attachments={attachments.Count}");
            var run = await _runClient.CreateRunAsync(request, ct);
            var runId = run?.ResolvedRunId;
            if (string.IsNullOrEmpty(runId))
            {
                throw new InvalidOperationException("No run id returned");
            }

            _activeRunId = runId;
            StatusText = $"运行中：{runId}";

            await foreach (var evt in _sseClient.StreamEventsAsync(runId, ct))
            {
                HandleEvent(evt);
            }

            assistant.IsStreaming = false;
            if (string.IsNullOrWhiteSpace(assistant.Text))
            {
                assistant.Text = BubbleText;
            }
            assistant.Status = "完成";
            _lastAssistantMessage = assistant;
            _history.Append(assistant);
            StatusText = "完成";

            if (_settings.Current.AutoSpeakResponses && !string.IsNullOrWhiteSpace(assistant.Text))
            {
                await SpeakMessageAsync(assistant, ct);
            }
        }
        catch (OperationCanceledException)
        {
            _stateMachine.OnCancelled();
            if (assistant is not null)
            {
                assistant.IsStreaming = false;
                assistant.Status = "已取消";
            }
            StatusText = "已取消";
            _log.Info("Run cancelled");
        }
        catch (Exception ex)
        {
            _stateMachine.OnRunFailed(ex.Message);
            var errorText = $"Error: {ex.Message}";
            BubbleText = errorText;
            if (assistant is not null)
            {
                assistant.IsStreaming = false;
                assistant.Status = "错误";
                assistant.Text = string.IsNullOrWhiteSpace(assistant.Text) ? errorText : assistant.Text + Environment.NewLine + errorText;
                _history.Append(assistant);
            }
            else
            {
                Messages.Add(new ChatMessage { Role = "assistant", Text = errorText, Status = "错误" });
            }
            StatusText = "错误";
            _log.Error("Run failed", ex);
        }
        finally
        {
            _activeRunId = null;
            _activeAssistantMessage = null;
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
                    _log.Error("Server stop failed", ex);
                }
            }

            _runCts.Cancel();
            _stateMachine.OnCancelled();
        }
    }

    public async Task TranscribeFileAsync(string audioPath)
    {
        if (IsTranscribing) return;
        IsTranscribing = true;
        StatusText = "语音转写中…";
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var text = await _stt.TranscribeFileAsync(audioPath, cts.Token);
            if (!string.IsNullOrWhiteSpace(text))
            {
                InputText = string.IsNullOrWhiteSpace(InputText) ? text : InputText + Environment.NewLine + text;
                StatusText = "语音已转成文字";
            }
            else
            {
                StatusText = "语音转写为空";
            }
        }
        catch (Exception ex)
        {
            StatusText = "语音转写失败";
            BubbleText = $"STT error: {ex.Message}";
            _log.Error("STT failed", ex);
        }
        finally
        {
            IsTranscribing = false;
        }
    }

    public async Task SpeakLastAssistantAsync()
    {
        var message = _lastAssistantMessage ?? Messages.LastOrDefault(m => m.Role == "assistant" && !string.IsNullOrWhiteSpace(m.Text));
        if (message is null) return;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        await SpeakMessageAsync(message, cts.Token);
    }

    public async Task PlayAudioAsync(string audioPath)
    {
        try
        {
            StatusText = "播放语音…";
            await _tts.PlayAsync(audioPath);
            StatusText = "播放完成";
        }
        catch (Exception ex)
        {
            StatusText = "播放失败";
            _log.Error("Audio playback failed", ex);
        }
    }

    private async Task SpeakMessageAsync(ChatMessage message, CancellationToken ct)
    {
        try
        {
            message.Status = "TTS 生成中…";
            StatusText = "TTS 生成中…";
            var audioPath = await _tts.SynthesizeAsync(message.Text, ct);
            message.AudioPath = audioPath;
            message.Status = "语音已生成";
            _history.Append(new ChatMessage
            {
                Role = "assistant",
                Text = $"[voice] {message.Text}",
                AudioPath = audioPath,
                Timestamp = DateTimeOffset.Now,
                Status = "voice",
            });
            await _tts.PlayAsync(audioPath);
            StatusText = "语音播放完成";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            message.Status = "TTS 失败";
            StatusText = "TTS 失败";
            _log.Error("TTS failed", ex);
        }
    }

    private void HandleEvent(RunEvent evt)
    {
        var type = evt.ResolvedType ?? string.Empty;
        var assistant = _activeAssistantMessage;

        switch (type)
        {
            case "reasoning.available":
                _stateMachine.OnReasoningAvailable();
                if (assistant is not null) assistant.Status = "有推理内容";
                _log.Info("reasoning.available");
                break;

            case "tool.started":
                _stateMachine.OnToolStarted(evt.ResolvedToolName);
                if (assistant is not null) assistant.Status = $"调用工具：{evt.ResolvedToolName}";
                _log.Info($"tool.started {evt.ResolvedToolName}");
                break;

            case "tool.completed":
                _stateMachine.OnToolCompleted(evt.ToolErrored, evt.ErrorText);
                if (assistant is not null) assistant.Status = evt.ToolErrored ? $"工具错误：{evt.ErrorText}" : "工具完成";
                if (evt.ToolErrored && !string.IsNullOrEmpty(evt.ErrorText))
                {
                    BubbleText = $"Tool error: {evt.ErrorText}";
                }
                _log.Info($"tool.completed {evt.ResolvedToolName} error={evt.ToolErrored}");
                break;

            case "message.delta":
            {
                var delta = evt.ResolvedDelta ?? string.Empty;
                if (delta.Length > 0)
                {
                    BubbleText += delta;
                    if (assistant is not null)
                    {
                        assistant.Text += delta;
                        assistant.Status = "回复中…";
                    }
                }
                _stateMachine.OnMessageDelta();
                break;
            }

            case "run.completed":
                _stateMachine.OnRunCompleted();
                if (assistant is not null && string.IsNullOrWhiteSpace(assistant.Text) && !string.IsNullOrWhiteSpace(evt.ResolvedOutput))
                {
                    assistant.Text = evt.ResolvedOutput!;
                    BubbleText = assistant.Text;
                }
                if (assistant is not null) assistant.Status = "完成";
                _log.Info("run.completed");
                break;

            case "run.failed":
                _stateMachine.OnRunFailed(evt.ErrorText);
                if (!string.IsNullOrEmpty(evt.ErrorText))
                {
                    BubbleText = $"Error: {evt.ErrorText}";
                    if (assistant is not null)
                    {
                        assistant.Text = BubbleText;
                        assistant.Status = "错误";
                    }
                }
                _log.Error($"run.failed {evt.ErrorText}");
                break;

            case "run.cancelled":
                _stateMachine.OnCancelled();
                if (assistant is not null) assistant.Status = "已取消";
                _log.Info("run.cancelled");
                break;
        }
    }

    private object BuildRunInput(string input, IReadOnlyList<AttachmentItem> attachments)
    {
        var prompt = BuildPromptWithTextAttachments(input, attachments);
        var imageAttachments = attachments.Where(a => a.Kind == "image").ToList();
        if (imageAttachments.Count == 0)
        {
            return prompt;
        }

        var parts = new List<RunContentPart>
        {
            RunContentPart.TextPart(string.IsNullOrWhiteSpace(prompt) ? "请分析这些图片。" : prompt),
        };

        foreach (var attachment in imageAttachments)
        {
            var dataUrl = BuildImageDataUrl(attachment);
            if (dataUrl is not null)
            {
                parts.Add(RunContentPart.ImagePart(dataUrl));
            }
        }

        return new List<RunInputMessage>
        {
            new() { Role = "user", Content = parts },
        };
    }

    private string BuildPromptWithTextAttachments(string input, IReadOnlyList<AttachmentItem> attachments)
    {
        var chunks = new List<string>();
        if (!string.IsNullOrWhiteSpace(input)) chunks.Add(input.Trim());

        var maxBytes = Math.Max(_settings.Current.MaxAttachmentBytes, 16 * 1024);
        foreach (var attachment in attachments.Where(a => a.Kind != "image"))
        {
            if (attachment.SizeBytes > maxBytes)
            {
                chunks.Add($"\n[附件 {attachment.Name} 已跳过：{attachment.SizeBytes} bytes 超过限制 {maxBytes} bytes]");
                continue;
            }

            if (attachment.Kind != "text")
            {
                chunks.Add($"\n[附件 {attachment.Name} 是非文本文件，当前版本只会发送文本/代码/Markdown 与图片]");
                continue;
            }

            try
            {
                var content = File.ReadAllText(attachment.Path);
                chunks.Add($"\n--- 附件：{attachment.Name} ---\n{content}\n--- 附件结束：{attachment.Name} ---");
            }
            catch (Exception ex)
            {
                chunks.Add($"\n[附件 {attachment.Name} 读取失败：{ex.Message}]");
                _log.Error($"Attachment read failed: {attachment.Path}", ex);
            }
        }

        if (chunks.Count == 0 && attachments.Count > 0)
        {
            chunks.Add("请查看我提交的附件。");
        }

        return string.Join(Environment.NewLine, chunks).Trim();
    }

    private string? BuildImageDataUrl(AttachmentItem attachment)
    {
        var maxBytes = Math.Max(_settings.Current.MaxAttachmentBytes, 16 * 1024);
        if (attachment.SizeBytes > maxBytes)
        {
            _log.Info($"Image attachment skipped by size limit: {attachment.Name}");
            return null;
        }

        try
        {
            var bytes = File.ReadAllBytes(attachment.Path);
            var mime = Path.GetExtension(attachment.Path).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                _ => "application/octet-stream",
            };
            return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception ex)
        {
            _log.Error($"Image attachment read failed: {attachment.Path}", ex);
            return null;
        }
    }

    private static string? BuildAttachmentSummary(IReadOnlyList<AttachmentItem> attachments)
    {
        if (attachments.Count == 0) return null;
        return string.Join("\n", attachments.Select(a => $"📎 {a.Display}"));
    }

    public void Dispose()
    {
        _runCts?.Cancel();
        _runCts?.Dispose();
        _tts.Stop();
        _stateMachine.Dispose();
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
