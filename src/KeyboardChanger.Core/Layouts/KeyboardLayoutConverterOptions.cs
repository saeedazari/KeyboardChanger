namespace KeyboardChanger.Core.Layouts;

/// <summary>Behaviour switches for <see cref="KeyboardLayoutConverter"/>.</summary>
public sealed record KeyboardLayoutConverterOptions
{
    /// <summary>Options for English to Persian conversion.</summary>
    public static KeyboardLayoutConverterOptions Default { get; } = new();

    /// <summary>Options for Persian to English conversion.</summary>
    public static KeyboardLayoutConverterOptions PersianSource { get; } = new()
    {
        NormalizePersianSource = true,
        TreatLatinUppercaseAsLowercase = false,
    };

    /// <summary>
    /// Normalize Arabic variants (ك, ي, ى) and Arabic-Indic digits to their
    /// Persian forms before mapping Persian text back to the Latin layout.
    /// </summary>
    public bool NormalizePersianSource { get; init; }

    /// <summary>
    /// Map A-Z to the same key state as a-z. Persian has no letter case, so a
    /// capitalized English word typed with a Persian layout must still produce
    /// the plain Persian letters; otherwise every capital letter would become a
    /// diacritic or an Arabic variant. Enabled for English to Persian conversion
    /// and disabled when the text itself came from a Persian layout.
    /// </summary>
    public bool TreatLatinUppercaseAsLowercase { get; init; } = true;
}
