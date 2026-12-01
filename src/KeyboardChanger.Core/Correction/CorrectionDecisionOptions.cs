namespace KeyboardChanger.Core.Correction;

/// <summary>
/// Tunable thresholds of <see cref="CorrectionDecisionEngine"/>. Defaults are
/// deliberately conservative: an automatic replacement needs a clearly better
/// text, otherwise the engine stays out of the way.
/// </summary>
public sealed record CorrectionDecisionOptions
{
    /// <summary>The default, conservative thresholds.</summary>
    public static CorrectionDecisionOptions Default { get; } = new();

    /// <summary>Minimum score advantage for an automatic replacement.</summary>
    public double HighConfidenceDelta { get; init; } = 0.18;

    /// <summary>Minimum score advantage for a suggestion.</summary>
    public double MediumConfidenceDelta { get; init; } = 0.10;

    /// <summary>Both the typed and the converted text need at least this many word tokens.</summary>
    public int MinimumTokenCount { get; init; } = 2;

    /// <summary>Absolute plausibility the converted text must reach for an automatic replacement.</summary>
    public double HighConfidenceMinimumScore { get; init; } = 0.50;

    /// <summary>Absolute plausibility the converted text must reach for a suggestion.</summary>
    public double MediumConfidenceMinimumScore { get; init; } = 0.30;

    /// <summary>Validates the thresholds and throws when a value is out of range.</summary>
    public void Validate()
    {
        if (MinimumTokenCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(MinimumTokenCount), MinimumTokenCount, "At least one token is required.");
        }

        RequireScore(nameof(HighConfidenceMinimumScore), HighConfidenceMinimumScore);
        RequireScore(nameof(MediumConfidenceMinimumScore), MediumConfidenceMinimumScore);
        RequireDelta(nameof(HighConfidenceDelta), HighConfidenceDelta);
        RequireDelta(nameof(MediumConfidenceDelta), MediumConfidenceDelta);

        if (MediumConfidenceDelta > HighConfidenceDelta)
        {
            throw new ArgumentException(
                $"{nameof(MediumConfidenceDelta)} must not be greater than {nameof(HighConfidenceDelta)}.",
                nameof(MediumConfidenceDelta));
        }

        if (MediumConfidenceMinimumScore > HighConfidenceMinimumScore)
        {
            throw new ArgumentException(
                $"{nameof(MediumConfidenceMinimumScore)} must not be greater than {nameof(HighConfidenceMinimumScore)}.",
                nameof(MediumConfidenceMinimumScore));
        }
    }

    private static void RequireScore(string name, double value)
    {
        if (double.IsNaN(value) || value < 0 || value > 1)
        {
            throw new ArgumentOutOfRangeException(name, value, "Scores must be in [0, 1].");
        }
    }

    private static void RequireDelta(string name, double value)
    {
        if (double.IsNaN(value) || value < 0 || value > 1)
        {
            throw new ArgumentOutOfRangeException(name, value, "Deltas must be in [0, 1].");
        }
    }
}
