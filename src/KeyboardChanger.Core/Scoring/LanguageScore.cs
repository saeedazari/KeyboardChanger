namespace KeyboardChanger.Core.Scoring;

/// <summary>
/// How plausible a text is in one language, measured only from offline
/// dictionaries. All values are deterministic: the same text and dictionaries
/// always produce the same score.
/// </summary>
/// <param name="TokenCount">Number of word tokens that could be looked up.</param>
/// <param name="KnownTokenCount">Number of tokens found in the dictionary.</param>
/// <param name="WeightedKnownRatio">
/// Sum of the tier weights of the known tokens divided by <paramref name="TokenCount"/>,
/// so unknown tokens lower the score and rarer words count less than common ones.
/// </param>
/// <param name="Score">The plausibility score in <c>[0, 1]</c>.</param>
public sealed record LanguageScore(
    int TokenCount,
    int KnownTokenCount,
    double WeightedKnownRatio,
    double Score)
{
    /// <summary>A score for text with no usable words.</summary>
    public static LanguageScore Empty { get; } = new(0, 0, 0, 0);

    /// <summary><see langword="true"/> when at least one token was looked up.</summary>
    public bool HasTokens => TokenCount > 0;
}

/// <summary>Tunable weights of <see cref="LanguageScoringEngine"/>.</summary>
public sealed record LanguageScoringOptions
{
    /// <summary>Default weights: tier 1 words count fully, rarer words progressively less.</summary>
    public static LanguageScoringOptions Default { get; } = new();

    /// <summary>
    /// Weight per dictionary tier; index 0 is tier 1. Tiers beyond the array
    /// reuse the last value. Every weight must be in <c>(0, 1]</c>.
    /// </summary>
    public IReadOnlyList<double> TierWeights { get; init; } = new[] { 1.0, 0.8, 0.6, 0.5, 0.4, 0.35, 0.3 };

    /// <summary>Texts with fewer tokens than this are not scored beyond <see cref="LanguageScore.Empty"/>.</summary>
    public int MinimumTokens { get; init; } = 1;

    /// <summary>Gets the weight of a dictionary tier (1-based).</summary>
    public double WeightFor(int tier)
    {
        if (tier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(tier), tier, "Dictionary tiers start at 1.");
        }

        if (TierWeights.Count == 0)
        {
            throw new InvalidOperationException($"{nameof(TierWeights)} must contain at least one weight.");
        }

        int index = Math.Min(tier - 1, TierWeights.Count - 1);
        return TierWeights[index];
    }

    /// <summary>Validates the options and throws when a value is outside its range.</summary>
    public void Validate()
    {
        if (MinimumTokens < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumTokens), MinimumTokens, "At least one token is required.");
        }

        if (TierWeights.Count == 0)
        {
            throw new ArgumentException($"{nameof(TierWeights)} must contain at least one weight.", nameof(TierWeights));
        }

        foreach (double weight in TierWeights)
        {
            if (double.IsNaN(weight) || weight <= 0 || weight > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(TierWeights), weight, "Tier weights must be in (0, 1].");
            }
        }
    }
}
