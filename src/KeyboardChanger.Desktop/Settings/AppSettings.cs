using System;

namespace KeyboardChanger.Desktop.Settings;

/// <summary>The preferred destination layout when switching from English to Persian.</summary>
public enum TypedLayoutMode
{
    /// <summary>Choose an installed Persian variant automatically (recommended).</summary>
    Automatic = 0,

    UsEnglish,

    PersianStandard,

    PersianLegacy,
}

/// <summary>
/// Everything the application persists. Preferences and aggregate behaviour only: the settings
/// file never contains typed text, field contents, window titles or any other user data.
/// </summary>
public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;

    public bool ShowSuggestions { get; set; } = true;

    public bool TreatUnknownFieldsAsSecure { get; set; } = true;

    public bool StartWithWindows { get; set; }

    /// <summary>
    /// Switches the input language of the corrected window to the layout the corrected text belongs
    /// to, so typing continues in the right language instead of the wrong one.
    /// </summary>
    public bool SwitchLayoutAfterCorrection { get; set; } = true;

    public TypedLayoutMode TypedLayout { get; set; } = TypedLayoutMode.Automatic;

    public int MaxCharacters { get; set; } = 256;

    public int MaximumCharactersToDelete { get; set; } = 512;

    public int SuggestionSeconds { get; set; } = 10;

    /// <summary>
    /// Keeps externally edited or corrupt values inside the ranges the engine accepts, so a bad
    /// settings file can never produce an oversized buffer or a zero-length undo window.
    /// </summary>
    public void Sanitize()
    {
        if (!Enum.IsDefined(TypedLayout) || TypedLayout == TypedLayoutMode.UsEnglish)
        {
            TypedLayout = TypedLayoutMode.Automatic;
        }

        MaxCharacters = Math.Clamp(MaxCharacters, 16, 1024);
        MaximumCharactersToDelete = Math.Clamp(MaximumCharactersToDelete, 8, 2048);
        SuggestionSeconds = Math.Clamp(SuggestionSeconds, 3, 60);
    }
}
