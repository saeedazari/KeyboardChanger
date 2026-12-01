namespace KeyboardChanger.Core.Dictionaries;

/// <summary>
/// The natural languages for which the application ships an offline dictionary.
/// </summary>
public enum Language
{
    /// <summary>English, stored as lowercase ASCII letters.</summary>
    English = 0,

    /// <summary>Persian (Farsi), stored with Persian letters and no zero-width joiners.</summary>
    Persian = 1,
}
