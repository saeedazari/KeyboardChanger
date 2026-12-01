using KeyboardChanger.Core.Text;

namespace KeyboardChanger.Core.Dictionaries;

/// <summary>
/// Folds a raw dictionary entry or an already typed word into the single form used
/// as a dictionary key, and rejects anything that is not a plain word.
/// </summary>
/// <remarks>
/// The rules are shared by the dictionary builder and the runtime loader, so a word
/// is looked up with exactly the same folding that was applied when it was stored:
/// <list type="bullet">
/// <item>English is lowercased and must consist of ASCII letters only.</item>
/// <item>Persian is normalised with <see cref="PersianTextNormalizer"/> (Arabic
/// <c>ي</c>/<c>ك</c>/<c>ى</c> and Arabic-Indic digits become their Persian forms),
/// then ZWNJ/ZWJ are removed, and every remaining character must be a Persian
/// letter.</item>
/// <item>Both languages require 2 to 30 characters.</item>
/// </list>
/// </remarks>
public static class DictionaryWordNormalizer
{
    /// <summary>The shortest word that is stored in a dictionary.</summary>
    public const int MinimumWordLength = 2;

    /// <summary>The longest word that is stored in a dictionary.</summary>
    public const int MaximumWordLength = 30;

    private const char ZeroWidthNonJoiner = '\u200C';
    private const char ZeroWidthJoiner = '\u200D';
    private const char ByteOrderMark = '\uFEFF';

    /// <summary>
    /// Normalises <paramref name="raw"/> and validates it as a word of
    /// <paramref name="language"/>.
    /// </summary>
    /// <returns><see langword="true"/> when the value is a storable word.</returns>
    public static bool TryNormalize(Language language, string? raw, out string word)
    {
        word = string.Empty;
        if (raw is null)
        {
            return false;
        }

        string candidate = raw.Replace(ByteOrderMark.ToString(), string.Empty, StringComparison.Ordinal).Trim();
        if (candidate.Length == 0)
        {
            return false;
        }

        candidate = language switch
        {
            Language.English => candidate.ToLowerInvariant(),
            Language.Persian => NormalizePersian(candidate),
            _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
        };

        if (candidate.Length < MinimumWordLength || candidate.Length > MaximumWordLength)
        {
            return false;
        }

        foreach (char character in candidate)
        {
            if (!IsAllowedCharacter(language, character))
            {
                return false;
            }
        }

        word = candidate;
        return true;
    }

    /// <summary>Removes ZWNJ/ZWJ and folds Arabic variants, without validating.</summary>
    public static string NormalizePersian(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        string normalized = PersianTextNormalizer.Normalize(value);
        return normalized
            .Replace(ZeroWidthNonJoiner.ToString(), string.Empty, StringComparison.Ordinal)
            .Replace(ZeroWidthJoiner.ToString(), string.Empty, StringComparison.Ordinal);
    }

    private static bool IsAllowedCharacter(Language language, char character) => language switch
    {
        Language.English => character is >= 'a' and <= 'z',
        Language.Persian => IsPersianLetter(character),
        _ => false,
    };

    /// <summary>
    /// True for the Persian letters (including <c>پ چ ژ گ ک ی</c>) and the Arabic
    /// hamza/madda letters that appear in Persian words. Digits, diacritics,
    /// tatweel and Latin letters are not letters for dictionary purposes.
    /// </summary>
    private static bool IsPersianLetter(char character) =>
        (character is >= '\u0621' and <= '\u063A') ||
        (character is >= '\u0641' and <= '\u064A') ||
        character is '\u067E' or '\u0686' or '\u0698' or '\u06A9' or '\u06AF' or '\u06CC';
}
