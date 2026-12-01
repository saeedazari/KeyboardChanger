using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Tests;

/// <summary>Deterministic in-memory <see cref="IWordTierProvider"/> for scoring tests.</summary>
internal sealed class StubTierProvider : IWordTierProvider
{
    private readonly Dictionary<string, int> _tiers = new(StringComparer.Ordinal);

    public StubTierProvider(params (string Word, int Tier)[] entries)
    {
        foreach ((string word, int tier) in entries)
        {
            _tiers[word] = tier;
        }
    }

    public int? GetTier(string normalizedWord) =>
        _tiers.TryGetValue(normalizedWord, out int tier) ? tier : null;

    /// <summary>An engine where English uses <paramref name="english"/> and Persian uses <paramref name="persian"/>.</summary>
    public static LanguageScoringEngine Engine(
        StubTierProvider english,
        StubTierProvider persian,
        LanguageScoringOptions? options = null) =>
        new(
            new[]
            {
                new KeyValuePair<Language, IWordTierProvider>(Language.English, english),
                new KeyValuePair<Language, IWordTierProvider>(Language.Persian, persian),
            },
            options);
}
