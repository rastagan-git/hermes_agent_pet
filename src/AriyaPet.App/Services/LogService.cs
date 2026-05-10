using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace AriyaPet.App.Services;

public sealed class LogService
{
    private readonly string _path;
    private readonly object _lock = new();

    public LogService(SettingsService settings)
    {
        _path = Path.Combine(settings.LogsDirectory, "ariya-pet.log");
    }

    public string LogPath => _path;

    public ObservableCollection<string> RecentLines { get; } = new();

    public void Info(string message) => Write("INFO", message);

    public void Error(string message, Exception? ex = null) => Write("ERROR", ex is null ? message : $"{message} :: {ex.Message}");

    public string ReadTail(int maxLines = 500)
    {
        try
        {
            if (!File.Exists(_path)) return string.Empty;
            var lines = File.ReadLines(_path).TakeLast(maxLines);
            return string.Join(Environment.NewLine, lines);
        }
        catch
        {
            return string.Empty;
        }
    }

    public void ExportTo(string destinationPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        if (File.Exists(_path))
        {
            File.Copy(_path, destinationPath, overwrite: true);
        }
        else
        {
            File.WriteAllText(destinationPath, string.Empty);
        }
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}";
        try
        {
            lock (_lock)
            {
                File.AppendAllText(_path, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging cannot break the pet.
        }

        try
        {
            RecentLines.Add(line);
            while (RecentLines.Count > 300)
            {
                RecentLines.RemoveAt(0);
            }
        }
        catch
        {
            // ObservableCollection updates are best-effort; file log is source of truth.
        }
    }
}
