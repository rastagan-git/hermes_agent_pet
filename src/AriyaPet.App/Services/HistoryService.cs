using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AriyaPet.App.Models;

namespace AriyaPet.App.Services;

public sealed class HistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
    };

    private readonly string _path;
    private readonly object _lock = new();

    public HistoryService(SettingsService settings)
    {
        _path = Path.Combine(settings.SettingsDirectory, "history.jsonl");
    }

    public string HistoryPath => _path;

    public void Append(ChatMessage message)
    {
        try
        {
            var record = new HistoryRecord
            {
                Id = message.Id,
                Role = message.Role,
                Text = message.Text,
                AttachmentSummary = message.AttachmentSummary,
                AudioPath = message.AudioPath,
                Status = message.Status,
                Timestamp = message.Timestamp,
            };
            var line = JsonSerializer.Serialize(record, JsonOptions);
            lock (_lock)
            {
                File.AppendAllText(_path, line + Environment.NewLine);
            }
        }
        catch
        {
            // History should never break chat.
        }
    }

    public IReadOnlyList<ChatMessage> LoadRecent(int limit = 100)
    {
        var messages = new List<ChatMessage>();
        try
        {
            if (!File.Exists(_path)) return messages;
            var lines = File.ReadAllLines(_path);
            var start = Math.Max(0, lines.Length - limit);
            for (var i = start; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                var record = JsonSerializer.Deserialize<HistoryRecord>(lines[i]);
                if (record is null) continue;
                messages.Add(new ChatMessage
                {
                    Id = record.Id ?? Guid.NewGuid().ToString("N"),
                    Role = record.Role ?? "assistant",
                    Text = record.Text ?? string.Empty,
                    AttachmentSummary = record.AttachmentSummary,
                    AudioPath = record.AudioPath,
                    Status = record.Status,
                    Timestamp = record.Timestamp == default ? DateTimeOffset.Now : record.Timestamp,
                });
            }
        }
        catch
        {
            // Corrupt history is ignored rather than blocking startup.
        }
        return messages;
    }

    private sealed class HistoryRecord
    {
        public string? Id { get; set; }
        public string? Role { get; set; }
        public string? Text { get; set; }
        public string? AttachmentSummary { get; set; }
        public string? AudioPath { get; set; }
        public string? Status { get; set; }
        public DateTimeOffset Timestamp { get; set; }
    }
}
