using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AriyaPet.App.Services;

public sealed class AppSettings
{
    [JsonPropertyName("baseUrl")]
    public string? BaseUrl { get; set; }

    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("windowLeft")]
    public double? WindowLeft { get; set; }

    [JsonPropertyName("windowTop")]
    public double? WindowTop { get; set; }
}

/// <summary>
/// Loads/saves <see cref="AppSettings"/> as JSON in
/// %APPDATA%\AriyaPet\settings.json. The API key is stored separately
/// via <see cref="SecretStore"/>.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _path;
    private AppSettings _current;

    public SettingsService()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AriyaPet");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
        _current = Load();
    }

    public AppSettings Current => _current;

    public string SettingsDirectory => Path.GetDirectoryName(_path)!;

    public void Update(Action<AppSettings> mutator)
    {
        mutator(_current);
        Save();
    }

    public void UpdateWindowPosition(double left, double top)
    {
        _current.WindowLeft = left;
        _current.WindowTop = top;
        Save();
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var json = File.ReadAllText(_path);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // ignore corrupt settings file
        }
        return new AppSettings();
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_current, JsonOptions);
            File.WriteAllText(_path, json);
        }
        catch
        {
            // best-effort persistence
        }
    }
}
