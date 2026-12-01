using System.Text;
using KeyboardChanger.Core.Dictionaries;

namespace KeyboardChanger.Core.Scoring;

/// <summary>
/// Splits a text into the word tokens that are looked up in a
/// <see cref="LanguageDictionary"/>.
/// </summary>
/// <remarks>
/// A token is a maximal run of letters of the target language; whitespace,
/// punctuation, digits, symbols and characters of the other script separate
/// tokens. Every token is folded with <see cref="DictionaryWordNormalizer"/>,
/// so the tokenizer produces exactly the form the dictionary stores (lowercase
/// ASCII for English, Persian letters without ZWNJ for Persian).
/// Runs the normalizer rejects (single letters, digits, mixed scripts) are not
/// returned, because they can never be dictionary words.
/// </remarks>
public static class WordTokenizer
{
    private const char ZeroWidthNonJoiner = '\u200C';
    private const char ZeroWidthJoiner = '\u200D';

    /// <summary>Tokenizes <paramref name="text"/> for <paramref name="language"/>.</summary>
    public static IReadOnlyList<string> Tokenize(string? text, Language language)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        var tokens = new List<string>();
        var buffer = new StringBuilder();
        foreach (char character in text)
        {
            if (IsWordCharacter(language, character))
            {
                buffer.Append(character);
                continue;
            }

            Flush(language, buffer, tokens);
        }

        Flush(language, buffer, tokens);
        return tokens;
    }

    private static void Flush(Language language, StringBuilder buffer, List<string> tokens)
    {
        if (buffer.Length == 0)
        {
            return;
        }

        string run = buffer.ToString();
        buffer.Clear();

        if (DictionaryWordNormalizer.TryNormalize(language, run, out string word))
        {
            tokens.Add(word);
        }
    }

    internal static bool IsWordCharacter(Language language, char character) => language switch
    {
        Language.English => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z',
        Language.Persian => IsPersianWordCharacter(character),
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
    };

    /// <summary>
    /// Persian letters plus the zero-width joiner characters, which are part of a
    /// word (they are folded away during normalisation). Digits, diacritics and
    /// Arabic presentation forms are separators.
    /// </summary>
    private static bool IsPersianWordCharacter(char character)
    {
        if (character is ZeroWidthNonJoiner or ZeroWidthJoiner)
        {
            return true;
        }

        if (character is >= '\u06F0' and <= '\u06F9') // Persian digits ۰-۹
        {
            return false;
        }

        if (character is >= '\u0660' and <= '\u0669') // Arabic-Indic digits ٠-٩
        {
            return false;
        }

        return character is >= '\u0621' and <= '\u063A'
            or >= '\u0641' and <= '\u064A'
            or '\u067E' or '\u0686' or '\u0698' or '\u06A9' or '\u06AF' or '\u06CC';
    }
}
