using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Correction;

/// <summary>
/// Decides whether a physical-layout conversion is more plausible than the text
/// the user actually typed, and with what confidence.
/// </summary>
/// <remarks>
/// The comparison is directional on purpose: the typed text is scored as the
/// source language and the converted text as the target language, so a
/// conversion is only accepted when the result reads better than the original.
/// Anything ambiguous resolves to <see cref="CorrectionConfidence.None"/>.
/// </remarks>
public sealed class CorrectionDecisionEngine
{
    // These forms are missing or weakly ranked in the spelling lists but useful for layout detection.
    private static readonly HashSet<string> CommonEnglishForms = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "i", "don't", "can't", "won't", "isn't", "aren't", "didn't", "doesn't",
        "i'm", "i've", "i'll", "it's", "that's", "what's", "you're", "we're", "they're",
        "git", "dotnet",
    };

    private readonly LanguageScoringEngine _scoring;
    private readonly CorrectionDecisionOptions _options;

    public CorrectionDecisionEngine(LanguageScoringEngine scoring, CorrectionDecisionOptions? options = null)
    {
        _scoring = scoring ?? throw new ArgumentNullException(nameof(scoring));
        _options = options ?? CorrectionDecisionOptions.Default;
        _options.Validate();
    }

    /// <summary>The thresholds in use.</summary>
    public CorrectionDecisionOptions Options => _options;

    /// <summary>Scores the typed text in <paramref name="sourceLanguage"/>.</summary>
    public LanguageScore ScoreOriginal(string text, Language sourceLanguage) =>
        _scoring.Score(text, sourceLanguage);

    /// <summary>Decides about one candidate, or returns a no-change decision when it is <see langword="null"/>.</summary>
    public CorrectionDecision Decide(
        string originalText,
        Language sourceLanguage,
        CorrectionCandidate? candidate)
    {
        if (candidate is null)
        {
            return CorrectionDecision.NoChange(LanguageScore.Empty, LanguageScore.Empty);
        }

        LanguageScore original = _scoring.Score(originalText, sourceLanguage);
        LanguageScore converted = _scoring.Score(candidate.ConvertedText, candidate.TargetLanguage);

        if (original.TokenCount < _options.MinimumTokenCount ||
            converted.TokenCount < _options.MinimumTokenCount)
        {
            return CorrectionDecision.NoChange(original, converted);
        }

        return Compare(candidate, original, converted);
    }

    internal static bool IsCommonEnglishForm(string text) => CommonEnglishForms.Contains(text);

    internal CorrectionDecision DecideCompletedWord(
        string original, Language sourceLanguage, string converted, CorrectionCandidate candidate) =>
        Compare(candidate, ScoreWord(original, sourceLanguage), ScoreWord(converted, candidate.TargetLanguage));

    private LanguageScore ScoreWord(string text, Language language) =>
        language == Language.English && IsCommonEnglishForm(text)
            ? new LanguageScore(1, 1, 1, 1)
            : _scoring.Score(text, language);

    private CorrectionDecision Compare(CorrectionCandidate candidate, LanguageScore original, LanguageScore converted)
    {
        double delta = converted.Score - original.Score;

        if (delta >= _options.HighConfidenceDelta &&
            converted.Score >= _options.HighConfidenceMinimumScore)
        {
            return new CorrectionDecision(CorrectionConfidence.High, candidate, original, converted);
        }

        if (delta >= _options.MediumConfidenceDelta &&
            converted.Score >= _options.MediumConfidenceMinimumScore)
        {
            return new CorrectionDecision(CorrectionConfidence.Medium, candidate, original, converted);
        }

        return CorrectionDecision.NoChange(original, converted);
    }

    /// <summary>Evaluates several candidates and keeps the most convincing one.</summary>
    public CorrectionDecision DecideBest(
        string originalText,
        Language sourceLanguage,
        IEnumerable<CorrectionCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        CorrectionDecision? best = null;
        foreach (CorrectionCandidate candidate in candidates)
        {
            CorrectionDecision decision = Decide(originalText, sourceLanguage, candidate);
            if (decision.Confidence == CorrectionConfidence.None)
            {
                continue;
            }

            if (best is null || decision.Delta > best.Delta)
            {
                best = decision;
            }
        }

        return best ?? CorrectionDecision.NoChange(LanguageScore.Empty, LanguageScore.Empty);
    }
}
