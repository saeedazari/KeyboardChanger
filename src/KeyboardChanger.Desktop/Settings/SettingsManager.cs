using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KeyboardChanger.Desktop.Settings;

/// <summary>
/// Reads and writes <c>settings.json</c> in <c>%APPDATA%\KeyboardChanger</c>. Loading is tolerant:
/// a missing, unreadable or malformed file falls back to defaults and leaves a readable warning
/// instead of preventing the application from starting.
/// </summary>
public sealed class SettingsManager
{
    private const string FileName = "settings.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public SettingsManager(string? directory = null)
    {
        DirectoryPath = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeyboardChanger");
    }

    public string DirectoryPath { get; }

    public string FilePath => Path.Combine(DirectoryPath, FileName);

    /// <summary>Why the last load did not use the file, or null when it loaded cleanly.</summary>
    public string? LastLoadError { get; private set; }

    public AppSettings Load()
    {
        LastLoadError = null;

        try
        {
            if (!File.Exists(FilePath))
            {
                return new AppSettings();
            }

            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(
                File.ReadAllText(FilePath),
                SerializerOptions);

            if (settings is null)
            {
                LastLoadError = $"{FilePath} did not contain a settings object; defaults were used.";
                return new AppSettings();
            }

            settings.Sanitize();
            return settings;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException
            or NotSupportedException)
        {
            LastLoadError = $"Could not read {FilePath}: {exception.Message} Defaults were used.";
            return new AppSettings();
        }
    }

    public bool TrySave(AppSettings settings, out string? error)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Sanitize();

        try
        {
            Directory.CreateDirectory(DirectoryPath);

            // Write beside the target first so a crash cannot leave a half-written settings file.
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, SerializerOptions));
            File.Move(temporary, FilePath, overwrite: true);

            error = null;
            return true;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or NotSupportedException)
        {
            error = $"Could not write {FilePath}: {exception.Message}";
            return false;
        }
    }
}
