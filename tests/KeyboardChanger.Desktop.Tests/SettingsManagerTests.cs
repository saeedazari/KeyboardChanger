using System.IO;
using KeyboardChanger.Desktop.Settings;

namespace KeyboardChanger.Desktop.Tests;

/// <summary>
/// Settings storage is the only part of the desktop shell with real I/O, so it is the part the
/// suite can pin: defaults without a file, a round trip, corrupt input and range clamping.
/// </summary>
public sealed class SettingsManagerTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "KeyboardChanger.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void A_missing_file_yields_defaults_without_a_warning()
    {
        var manager = new SettingsManager(_directory);

        AppSettings settings = manager.Load();

        Assert.True(settings.Enabled);
        Assert.True(settings.ShowSuggestions);
        Assert.True(settings.TreatUnknownFieldsAsSecure);
        Assert.False(settings.StartWithWindows);
        Assert.Equal(TypedLayoutMode.Automatic, settings.TypedLayout);
        Assert.Null(manager.LastLoadError);
    }

    [Fact]
    public void Settings_round_trip_through_the_json_file()
    {
        var manager = new SettingsManager(_directory);
        var settings = new AppSettings
        {
            Enabled = false,
            ShowSuggestions = false,
            TreatUnknownFieldsAsSecure = false,
            StartWithWindows = true,
            TypedLayout = TypedLayoutMode.PersianStandard,
            MaxCharacters = 128,
            MaximumCharactersToDelete = 64,
            SuggestionSeconds = 5,
        };

        Assert.True(manager.TrySave(settings, out string? error), error);

        AppSettings loaded = new SettingsManager(_directory).Load();

        Assert.False(loaded.Enabled);
        Assert.False(loaded.ShowSuggestions);
        Assert.False(loaded.TreatUnknownFieldsAsSecure);
        Assert.True(loaded.StartWithWindows);
        Assert.Equal(TypedLayoutMode.PersianStandard, loaded.TypedLayout);
        Assert.Equal(128, loaded.MaxCharacters);
        Assert.Equal(64, loaded.MaximumCharactersToDelete);
        Assert.Equal(5, loaded.SuggestionSeconds);

        // Enums are stored by name so the file stays readable and stable.
        Assert.Contains("\"persianStandard\"", File.ReadAllText(manager.FilePath));
    }

    [Fact]
    public void A_corrupt_file_falls_back_to_defaults_and_reports_why()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), "{ this is not json");

        var manager = new SettingsManager(_directory);
        AppSettings settings = manager.Load();

        Assert.True(settings.Enabled);
        Assert.NotNull(manager.LastLoadError);
    }

    [Fact]
    public void Out_of_range_values_are_clamped()
    {
        var settings = new AppSettings
        {
            TypedLayout = (TypedLayoutMode)42,
            MaxCharacters = 1,
            MaximumCharactersToDelete = 100_000,
            SuggestionSeconds = 0,
        };

        settings.Sanitize();

        Assert.Equal(TypedLayoutMode.Automatic, settings.TypedLayout);
        Assert.Equal(16, settings.MaxCharacters);
        Assert.Equal(2048, settings.MaximumCharactersToDelete);
        Assert.Equal(3, settings.SuggestionSeconds);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
