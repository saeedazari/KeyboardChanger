using KeyboardChanger.Core.Dictionaries;

namespace KeyboardChanger.Core.Scoring;

/// <summary>
/// Connects the offline <see cref="LanguageDictionary"/> of phase 2 to the
/// scoring engine. The dictionary already normalises the word being looked up,
/// so casing, ZWNJ and Arabic variants do not matter.
/// </summary>
public sealed class DictionaryWordTierProvider : IWordTierProvider
{
    private readonly LanguageDictionary _dictionary;

    public DictionaryWordTierProvider(LanguageDictionary dictionary)
    {
        _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
    }

    /// <summary>Loads the dictionary embedded in the core assembly for <paramref name="language"/>.</summary>
    public static DictionaryWordTierProvider ForEmbeddedDictionary(Language language) =>
        new(LanguageDictionaryLoader.Get(language));

    /// <summary>The dictionary this provider reads.</summary>
    public LanguageDictionary Dictionary => _dictionary;

    /// <inheritdoc />
    public int? GetTier(string normalizedWord) =>
        _dictionary.TryGetTier(normalizedWord, out int tier) ? tier : null;
}
