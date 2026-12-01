using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// One layout pair to try: text typed with <paramref name="From"/> is expected to be
/// <paramref name="SourceLanguage"/>, and the conversion claims to be <paramref name="TargetLanguage"/>.
/// </summary>
public sealed record LayoutDirection(
    KeyboardLayout From,
    KeyboardLayout To,
    Language SourceLanguage,
    Language TargetLanguage)
{
    /// <summary>The English/Persian pair in both directions, using the built-in layout tables.</summary>
    public static IReadOnlyList<LayoutDirection> EnglishPersianPairs(KeyboardLayout? persian = null)
    {
        KeyboardLayout fa = persian ?? KeyboardLayouts.DefaultPersian;

        return new[]
        {
            new LayoutDirection(KeyboardLayouts.UsEnglish, fa, Language.English, Language.Persian),
            new LayoutDirection(fa, KeyboardLayouts.UsEnglish, Language.Persian, Language.English),
        };
    }
}
