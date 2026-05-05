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

    public SettingsViewModel(SettingsService settings, SecretStore secretStore)
    {
        _settings = settings;
        _secretStore = secretStore;

        var current = _settings.Current;
        _baseUrl = current.BaseUrl ?? string.Empty;
        _instructions = current.Instructions ?? string.Empty;
        _model = current.Model ?? string.Empty;
        _apiKey = _secretStore.LoadApiKey() ?? string.Empty;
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

    public void Save()
    {
        _settings.Update(s =>
        {
            s.BaseUrl = string.IsNullOrWhiteSpace(_baseUrl) ? null : _baseUrl.Trim();
            s.Instructions = string.IsNullOrWhiteSpace(_instructions) ? null : _instructions;
            s.Model = string.IsNullOrWhiteSpace(_model) ? null : _model.Trim();
        });
        _secretStore.SaveApiKey(_apiKey);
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
