using System.Text;
using KeyboardChanger.Core.Text;

namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// Converts text from one keyboard layout to another by key position: every
/// character is looked up as a key state in the source layout and replaced by
/// the character the target layout produces for the same key state.
/// Characters the source layout cannot produce are preserved, so digits,
/// punctuation, spaces, emoji and characters from other scripts survive.
/// </summary>
public sealed class KeyboardLayoutConverter
{
    private readonly KeyboardLayoutConverterOptions _options;

    public KeyboardLayoutConverter(
        KeyboardLayout sourceLayout,
        KeyboardLayout targetLayout,
        KeyboardLayoutConverterOptions? options = null)
    {
        SourceLayout = sourceLayout ?? throw new ArgumentNullException(nameof(sourceLayout));
        TargetLayout = targetLayout ?? throw new ArgumentNullException(nameof(targetLayout));
        _options = options ?? KeyboardLayoutConverterOptions.Default;
    }

    public KeyboardLayout SourceLayout { get; }

    public KeyboardLayout TargetLayout { get; }

    /// <summary>Converts <paramref name="text"/> and returns only the converted string.</summary>
    public string Convert(string text) => ConvertDetailed(text).Text;

    /// <summary>Converts <paramref name="text"/> and reports how much of it was mapped.</summary>
    public ConversionResult ConvertDetailed(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length == 0)
        {
            return ConversionResult.Empty;
        }

        string source = _options.NormalizePersianSource
            ? PersianTextNormalizer.Normalize(text)
            : text;

        var builder = new StringBuilder(source.Length);
        var preservedCharacters = new SortedSet<char>();
        int mappedCount = 0;
        int changedCount = 0;

        foreach (char character in source)
        {
            char lookup = character;
            if (_options.TreatLatinUppercaseAsLowercase && lookup is >= 'A' and <= 'Z')
            {
                lookup = (char)(lookup + ('a' - 'A'));
            }

            if (SourceLayout.TryGetKey(lookup, out PhysicalKey key) &&
                TargetLayout.TryGetCharacter(key, out char converted))
            {
                mappedCount++;
                if (converted != character)
                {
                    changedCount++;
                }

                builder.Append(converted);
            }
            else
            {
                preservedCharacters.Add(character);
                builder.Append(character);
            }
        }

        return new ConversionResult(
            builder.ToString(),
            mappedCount,
            changedCount,
            source.Length - mappedCount,
            preservedCharacters.ToArray());
    }
}
