using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Correction;

/// <summary>
/// Builds a candidate by converting the typed text through one physical layout
/// pair and asks the <see cref="CorrectionDecisionEngine"/> whether it is worth
/// applying.
/// </summary>
public sealed class CorrectionAnalyzer
{
    private readonly CorrectionDecisionEngine _decision;

    public CorrectionAnalyzer(CorrectionDecisionEngine decision)
    {
        _decision = decision ?? throw new ArgumentNullException(nameof(decision));
    }

    /// <summary>
    /// Converts <paramref name="text"/> from <paramref name="from"/> to
    /// <paramref name="to"/> by key position and scores the result as
    /// <paramref name="targetLanguage"/>.
    /// </summary>
    /// <remarks>
    /// When the physical conversion changes nothing, no candidate is built: a
    /// mapping that does not alter the text cannot be the fix.
    /// </remarks>
    public CorrectionDecision Analyze(
        string text,
        KeyboardLayout from,
        KeyboardLayout to,
        Language sourceLanguage,
        Language targetLanguage)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        string original = text ?? string.Empty;
        var converter = new KeyboardLayoutConverter(from, to);
        ConversionResult conversion = converter.ConvertDetailed(original);

        if (!conversion.HasChanges)
        {
            return CorrectionDecision.NoChange(
                _decision.ScoreOriginal(original, sourceLanguage),
                LanguageScore.Empty);
        }

        var candidate = CorrectionCandidate.FromLayouts(
            conversion.Text,
            targetLanguage,
            from,
            to);

        return _decision.Decide(original, sourceLanguage, candidate);
    }

    internal CorrectionDecision EvaluateCompletedWord(
        string originalWord, string convertedWord, string convertedText,
        KeyboardLayout from, KeyboardLayout to, Language sourceLanguage, Language targetLanguage) =>
        _decision.DecideCompletedWord(originalWord, sourceLanguage, convertedWord,
            CorrectionCandidate.FromLayouts(convertedText, targetLanguage, from, to));

    internal bool IsKnownEnglishWord(string word) =>
        CorrectionDecisionEngine.IsCommonEnglishForm(word) ||
        _decision.ScoreOriginal(word, Language.English).KnownTokenCount != 0;
}
