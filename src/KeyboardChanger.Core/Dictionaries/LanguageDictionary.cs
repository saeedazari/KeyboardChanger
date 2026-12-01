namespace KeyboardChanger.Core.Dictionaries;

/// <summary>
/// An immutable, offline word list for one language. Every word carries a tier:
/// <c>1</c> is the most common band of the source list, higher numbers are rarer
/// words. The scoring engine uses the tier as a coarse frequency signal.
/// </summary>
public sealed class LanguageDictionary
{
    /// <summary>An empty dictionary, useful as a neutral default.</summary>
    public static LanguageDictionary Empty(Language language) =>
        new(language, new SortedDictionary<string, int>(StringComparer.Ordinal));

    private readonly SortedDictionary<string, int> _entries;

    private LanguageDictionary(Language language, SortedDictionary<string, int> entries)
    {
        Language = language;
        _entries = entries;
        MaximumTier = entries.Count == 0 ? 0 : entries.Values.Max();
    }

    /// <summary>The language of the words in this dictionary.</summary>
    public Language Language { get; }

    /// <summary>The number of distinct stored words.</summary>
    public int Count => _entries.Count;

    /// <summary>The highest tier present, or <c>0</c> for an empty dictionary.</summary>
    public int MaximumTier { get; }

    /// <summary><see langword="true"/> when the dictionary contains no words.</summary>
    public bool IsEmpty => _entries.Count == 0;

    /// <summary>
    /// Builds a dictionary from raw entries. Words are normalised with
    /// <see cref="DictionaryWordNormalizer"/>; entries that are not valid words are
    /// skipped. When a word occurs more than once the lowest (most common) tier wins.
    /// </summary>
    public static LanguageDictionary Create(Language language, IEnumerable<KeyValuePair<string, int>> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var map = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, int> entry in entries)
        {
            if (entry.Value < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(entries),
                    entry.Value,
                    "Dictionary tiers start at 1.");
            }

            if (!DictionaryWordNormalizer.TryNormalize(language, entry.Key, out string word))
            {
                continue;
            }

            if (!map.TryGetValue(word, out int existingTier) || entry.Value < existingTier)
            {
                map[word] = entry.Value;
            }
        }

        return new LanguageDictionary(language, map);
    }

    /// <summary>
    /// Checks whether a word is in the dictionary. The word is normalised first, so
    /// casing, ZWNJ and Arabic variants do not affect the result.
    /// </summary>
    public bool Contains(string? word) => TryGetTier(word, out _);

    /// <summary>
    /// Looks a word up and reports its tier (1 = most common).
    /// </summary>
    public bool TryGetTier(string? word, out int tier)
    {
        tier = 0;
        return DictionaryWordNormalizer.TryNormalize(Language, word, out string normalized)
            && _entries.TryGetValue(normalized, out tier);
    }

    /// <summary>Enumerates the stored words in ordinal order.</summary>
    public IEnumerable<string> EnumerateWords() => _entries.Keys;
}
