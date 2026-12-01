namespace KeyboardChanger.Core.Layouts;

/// <summary>Result of converting a piece of text to the opposite layout.</summary>
public sealed class ConversionResult
{
    /// <summary>Result of converting empty text.</summary>
    public static ConversionResult Empty { get; } =
        new(string.Empty, 0, 0, 0, Array.Empty<char>());

    public ConversionResult(
        string text,
        int mappedCharacterCount,
        int changedCharacterCount,
        int preservedCharacterCount,
        IReadOnlyCollection<char> preservedCharacters)
    {
        Text = text ?? throw new ArgumentNullException(nameof(text));
        MappedCharacterCount = mappedCharacterCount;
        ChangedCharacterCount = changedCharacterCount;
        PreservedCharacterCount = preservedCharacterCount;
        PreservedCharacters = preservedCharacters ?? throw new ArgumentNullException(nameof(preservedCharacters));
    }

    /// <summary>The converted text. Always the same length as the input (measured in UTF-16 code units).</summary>
    public string Text { get; }

    /// <summary>Number of characters that had a key in the source layout.</summary>
    public int MappedCharacterCount { get; }

    /// <summary>Number of characters whose converted form differs from the original.</summary>
    public int ChangedCharacterCount { get; }

    /// <summary>Number of characters kept unchanged because they have no key in the source layout.</summary>
    public int PreservedCharacterCount { get; }

    /// <summary>Distinct characters that were kept unchanged.</summary>
    public IReadOnlyCollection<char> PreservedCharacters { get; }

    /// <summary>True when at least one character actually changed.</summary>
    public bool HasChanges => ChangedCharacterCount > 0;
}
