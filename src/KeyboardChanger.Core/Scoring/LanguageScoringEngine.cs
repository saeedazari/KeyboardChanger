using KeyboardChanger.Core.Dictionaries;

namespace KeyboardChanger.Core.Scoring;

/// <summary>
/// Scores how plausible a text is in a language using only offline
/// dictionaries: the fraction of word tokens that the dictionary knows,
/// weighted by how common each word is.
/// </summary>
/// <remarks>
/// This is not a language model. It has no context, no grammar and no
/// statistics beyond the tier of each word, which is exactly what keeps the
/// decision explainable and free of network access.
/// </remarks>
public sealed class LanguageScoringEngine
{
    private readonly IReadOnlyDictionary<Language, IWordTierProvider> _providers;
    private readonly LanguageScoringOptions _options;

    /// <summary>Creates an engine from explicit providers, one per supported language.</summary>
    public LanguageScoringEngine(
        IEnumerable<KeyValuePair<Language, IWordTierProvider>> providers,
        LanguageScoringOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(providers);

        _providers = providers.ToDictionary(pair => pair.Key, pair => pair.Value);
        _options = options ?? LanguageScoringOptions.Default;
        _options.Validate();
    }

    /// <summary>Creates an engine backed by the dictionaries embedded in the core assembly.</summary>
    public static LanguageScoringEngine ForEmbeddedDictionaries(LanguageScoringOptions? options = null) =>
        new(
            new[]
            {
                new KeyValuePair<Language, IWordTierProvider>(
                    Language.English,
                    DictionaryWordTierProvider.ForEmbeddedDictionary(Language.English)),
                new KeyValuePair<Language, IWordTierProvider>(
                    Language.Persian,
                    DictionaryWordTierProvider.ForEmbeddedDictionary(Language.Persian)),
            },
            options);

    /// <summary>The options this engine was created with.</summary>
    public LanguageScoringOptions Options => _options;

    /// <summary>Gets the tier provider used for <paramref name="language"/>.</summary>
    public IWordTierProvider GetProvider(Language language) =>
        _providers.TryGetValue(language, out IWordTierProvider? provider)
            ? provider
            : throw new InvalidOperationException($"No dictionary provider is configured for {language}.");

    /// <summary>Scores <paramref name="text"/> as a sample of <paramref name="language"/>.</summary>
    public LanguageScore Score(string? text, Language language)
    {
        IWordTierProvider provider = GetProvider(language);
        IReadOnlyList<string> tokens = WordTokenizer.Tokenize(text, language);

        if (tokens.Count == 0 || tokens.Count < _options.MinimumTokens)
        {
            return LanguageScore.Empty;
        }

        double weighted = 0;
        int known = 0;
        foreach (string token in tokens)
        {
            int? tier = provider.GetTier(token);
            if (tier is null)
            {
                continue;
            }

            if (tier < 1)
            {
                continue;
            }

            known++;
            weighted += _options.WeightFor(tier.Value);
        }

        // Unknown tokens contribute nothing but stay in the denominator, so a text
        // full of nonsense scores near zero instead of being rewarded for length.
        double ratio = weighted / tokens.Count;
        return new LanguageScore(tokens.Count, known, ratio, ratio);
    }
}
