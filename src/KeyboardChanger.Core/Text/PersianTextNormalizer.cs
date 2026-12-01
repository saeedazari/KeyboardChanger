using System.Text;

namespace KeyboardChanger.Core.Text;

/// <summary>
/// Normalizes Arabic character variants that are commonly found in Persian
/// text (from mobile keyboards, copy/paste or the legacy Persian layout) to the
/// Persian code points that the Persian keyboard layouts produce.
/// Normalization is 1:1 in UTF-16 code units and never removes characters.
/// </summary>
public static class PersianTextNormalizer
{
    /// <summary>Normalizes a single character.</summary>
    public static char NormalizeCharacter(char character) => character switch
    {
        '\u0643' => '\u06A9', // ARABIC LETTER KAF -> ARABIC LETTER KEHEH (ک)
        '\u064A' => '\u06CC', // ARABIC LETTER YEH -> FARSI YEH (ی)
        '\u0649' => '\u06CC', // ARABIC LETTER ALEF MAKSURA -> FARSI YEH (ی)
        >= '\u0660' and <= '\u0669' => (char)(character - '\u0660' + '\u06F0'), // Arabic-Indic digits -> Persian digits
        _ => character,
    };

    /// <summary>Normalizes every character of <paramref name="text"/>.</summary>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        int firstChange = -1;
        for (int index = 0; index < text.Length; index++)
        {
            if (NormalizeCharacter(text[index]) != text[index])
            {
                firstChange = index;
                break;
            }
        }

        if (firstChange < 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        builder.Append(text, 0, firstChange);

        for (int index = firstChange; index < text.Length; index++)
        {
            builder.Append(NormalizeCharacter(text[index]));
        }

        return builder.ToString();
    }
}
