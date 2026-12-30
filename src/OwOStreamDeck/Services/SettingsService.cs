using System.IO;
using System.Text.Json;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.Services;

public static class SettingsService
{
    private static readonly object _fileLock = new();
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    private static string GetFilePath() =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

    public static AppSettings Load()
    {
        lock (_fileLock)
        {
            string path = GetFilePath();
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            try
            {
                string json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                return settings ?? new AppSettings();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load settings.json: {ex.Message}");
                return new AppSettings();
            }
        }
    }

    public static void Save(AppSettings settings)
    {
        lock (_fileLock)
        {
            try
            {
                string path = GetFilePath();
                string json = JsonSerializer.Serialize(settings, _jsonOptions);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings.json: {ex.Message}");
            }
        }
    }
}
