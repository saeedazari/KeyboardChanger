using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Correction;

/// <summary>
/// The outcome of comparing the typed text with one physical-layout candidate.
/// </summary>
/// <param name="Confidence">The confidence level of the decision.</param>
/// <param name="Candidate">The accepted candidate, or <see langword="null"/> when nothing is applied.</param>
/// <param name="OriginalScore">How plausible the typed text is in its own language.</param>
/// <param name="ConvertedScore">How plausible the converted text is in the target language.</param>
public sealed record CorrectionDecision(
    CorrectionConfidence Confidence,
    CorrectionCandidate? Candidate,
    LanguageScore OriginalScore,
    LanguageScore ConvertedScore)
{
    /// <summary>How much more plausible the converted text is than the typed text.</summary>
    public double Delta => ConvertedScore.Score - OriginalScore.Score;

    /// <summary><see langword="true"/> when the conversion may be applied automatically.</summary>
    public bool ShouldApply => Confidence == CorrectionConfidence.High;

    /// <summary><see langword="true"/> when the conversion should at least be offered.</summary>
    public bool ShouldSuggest => Confidence >= CorrectionConfidence.Medium;

    /// <summary>The converted text, or <see langword="null"/> when there is nothing to offer.</summary>
    public string? SuggestedText => ShouldSuggest ? Candidate?.ConvertedText : null;

    /// <summary>Creates a decision that leaves the text untouched.</summary>
    public static CorrectionDecision NoChange(LanguageScore original, LanguageScore converted) =>
        new(CorrectionConfidence.None, null, original, converted);
}
