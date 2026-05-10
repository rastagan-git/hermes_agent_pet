using System.ComponentModel;
using System.Runtime.CompilerServices;
using AriyaPet.App.Services;

namespace AriyaPet.App.ViewModels;

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly SettingsService _settings;
    private readonly SecretStore _secretStore;

    private string _baseUrl;
    private string _apiKey;
    private string _instructions;
    private string _model;
    private string _sttEndpoint;
    private string _sttApiKey;
    private string _sttModel;
    private bool _autoSpeakResponses;
    private int _maxAttachmentMb;

    public SettingsViewModel(SettingsService settings, SecretStore secretStore)
    {
        _settings = settings;
        _secretStore = secretStore;

        var current = _settings.Current;
        _baseUrl = current.BaseUrl ?? string.Empty;
        _instructions = current.Instructions ?? string.Empty;
        _model = current.Model ?? string.Empty;
        _sttEndpoint = current.SttEndpoint ?? string.Empty;
        _sttModel = current.SttModel ?? "whisper-1";
        _autoSpeakResponses = current.AutoSpeakResponses;
        _maxAttachmentMb = Math.Max(1, current.MaxAttachmentBytes / (1024 * 1024));
        _apiKey = _secretStore.LoadApiKey() ?? string.Empty;
        _sttApiKey = _secretStore.LoadSttApiKey() ?? string.Empty;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string BaseUrl
    {
        get => _baseUrl;
        set => Set(ref _baseUrl, value);
    }

    public string ApiKey
    {
        get => _apiKey;
        set => Set(ref _apiKey, value);
    }

    public string Instructions
    {
        get => _instructions;
        set => Set(ref _instructions, value);
    }

    public string Model
    {
        get => _model;
        set => Set(ref _model, value);
    }

    public string SttEndpoint
    {
        get => _sttEndpoint;
        set => Set(ref _sttEndpoint, value);
    }

    public string SttApiKey
    {
        get => _sttApiKey;
        set => Set(ref _sttApiKey, value);
    }

    public string SttModel
    {
        get => _sttModel;
        set => Set(ref _sttModel, value);
    }

    public bool AutoSpeakResponses
    {
        get => _autoSpeakResponses;
        set => Set(ref _autoSpeakResponses, value);
    }

    public int MaxAttachmentMb
    {
        get => _maxAttachmentMb;
        set => Set(ref _maxAttachmentMb, Math.Max(1, value));
    }

    public void Save()
    {
        _settings.Update(s =>
        {
            s.BaseUrl = string.IsNullOrWhiteSpace(_baseUrl) ? null : _baseUrl.Trim();
            s.Instructions = string.IsNullOrWhiteSpace(_instructions) ? null : _instructions;
            s.Model = string.IsNullOrWhiteSpace(_model) ? null : _model.Trim();
            s.SttEndpoint = string.IsNullOrWhiteSpace(_sttEndpoint) ? null : _sttEndpoint.Trim();
            s.SttModel = string.IsNullOrWhiteSpace(_sttModel) ? "whisper-1" : _sttModel.Trim();
            s.AutoSpeakResponses = _autoSpeakResponses;
            s.MaxAttachmentBytes = Math.Max(1, _maxAttachmentMb) * 1024 * 1024;
        });
        _secretStore.SaveApiKey(_apiKey);
        _secretStore.SaveSttApiKey(_sttApiKey);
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
