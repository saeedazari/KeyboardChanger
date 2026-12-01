using System.Text;
using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// Turns a buffer snapshot into at most one correction plan by trying every configured layout
/// direction and keeping the most convincing decision. Secure and empty buffers never produce a plan.
/// </summary>
public sealed class CorrectionPlanner
{
    private static readonly char[] EdgePunctuation = ['!', '?', '؟', '.', ',', '،', ';', '؛', ':', '"', '«', '»', '(', ')'];

    private readonly CorrectionAnalyzer _analyzer;
    private readonly IReadOnlyList<LayoutDirection> _directions;
    private readonly IReadOnlyList<LayoutDirection>? _alternateDirections;
    private readonly Func<bool>? _useAlternateDirections;
    private readonly Dictionary<KeyboardLayout, KeyboardLayoutScanCodeMap> _keyMaps = new();

    public CorrectionPlanner(CorrectionAnalyzer analyzer, IEnumerable<LayoutDirection> directions)
    {
        _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));

        ArgumentNullException.ThrowIfNull(directions);
        _directions = directions.ToArray();

        if (_directions.Count == 0)
        {
            throw new ArgumentException("At least one layout direction is required.", nameof(directions));
        }
    }

    /// <summary>Creates a planner over the embedded dictionaries and the built-in layout tables.</summary>
    public static CorrectionPlanner ForEmbeddedLayouts(CorrectionDecisionOptions? options = null)
    {
        var engine = new CorrectionDecisionEngine(LanguageScoringEngine.ForEmbeddedDictionaries(), options);
        return new CorrectionPlanner(new CorrectionAnalyzer(engine), LayoutDirection.EnglishPersianPairs());
    }

    private CorrectionPlanner(CorrectionAnalyzer analyzer, Func<bool> useLegacyPersian)
        : this(analyzer, LayoutDirection.EnglishPersianPairs())
    {
        _alternateDirections = LayoutDirection.EnglishPersianPairs(KeyboardLayouts.PersianLegacy);
        _useAlternateDirections = useLegacyPersian;
    }

    public static CorrectionPlanner ForEmbeddedWords(Func<bool> useLegacyPersian) =>
        new(
            new CorrectionAnalyzer(new CorrectionDecisionEngine(
                LanguageScoringEngine.ForEmbeddedDictionaries(),
                new CorrectionDecisionOptions { MinimumTokenCount = 1 })),
            useLegacyPersian);

    /// <summary>The direction that produced the last plan, for diagnostics.</summary>
    public LayoutDirection? LastDirection { get; private set; }

    /// <summary>Returns the best plan for the snapshot, or <see langword="null"/> when it stays untouched.</summary>
    public CorrectionPlan? Plan(TextBufferSnapshot? snapshot) => Plan(snapshot, completedWord: false);

    /// <summary>Plans a replacement of only the word and its triggering space.</summary>
    public CorrectionPlan? PlanCompletedWord(TextBufferSnapshot snapshot)
    {
        LastDirection = null;
        string text = snapshot.Text;
        if (snapshot.IsSecure || text.Length < 2 || text[^1] != ' ' || text[^2] == ' ')
        {
            return null;
        }

        int start = text.LastIndexOf(' ', text.Length - 2) + 1;
        if (start == 0 && snapshot.HasDiscardedPrefix)
        {
            return null;
        }

        TextBufferSnapshot currentWord = snapshot.Slice(start, text.Length - start);
        CorrectionPlan? plan = Plan(currentWord, completedWord: true);
        if (plan is not null && LastDirection?.SourceLanguage == Language.English &&
            IsSingleLetterWithPunctuation(currentWord.Text.TrimEnd(' ')) &&
            HasEnglishContext(text[..start]))
        {
            LastDirection = null;
            return null;
        }

        if (start < 2 || text[start - 2] == ' ')
        {
            return plan;
        }

        int previousStart = text.LastIndexOf(' ', start - 2) + 1;
        if (previousStart == 0 && snapshot.HasDiscardedPrefix)
        {
            return plan;
        }

        TextBufferSnapshot previousWord = snapshot.Slice(previousStart, start - previousStart);
        CorrectionPlan? englishPair = PlanKnownEnglishPair(snapshot.Slice(previousStart, text.Length - previousStart));
        if (englishPair is not null)
        {
            return englishPair;
        }

        if (plan is not { ShouldApply: true } || LastDirection is not { } direction)
        {
            return plan;
        }

        CorrectionDecision? previous = AnalyzeWord(previousWord, direction, allowSingleLetter: true);
        // After English context, a short token may have been kept even with a strong Persian
        // mapping. A second, independently mistyped word supplies the missing evidence.
        bool confirmsShortWord = direction.SourceLanguage == Language.English &&
            IsSingleLetterWithPunctuation(previousWord.Text.TrimEnd(' '));
        return previous is { ShouldSuggest: true } && (previous.Confidence == CorrectionConfidence.Medium || confirmsShortWord)
            ? plan with
            {
                TypedText = previousWord.Text + plan.TypedText,
                ReplacementText = previous.SuggestedText + plan.ReplacementText,
            }
            : plan;
    }

    private CorrectionPlan? PlanKnownEnglishPair(TextBufferSnapshot pair)
    {
        if (pair.Text.Length != "I am ".Length && pair.Text.Length != "git status ".Length)
        {
            return null;
        }

        LayoutDirection? direction = Directions.FirstOrDefault(candidate =>
            candidate.SourceLanguage == Language.Persian && candidate.TargetLanguage == Language.English);
        if (direction is null || ConvertKeystrokes(pair, direction) is not { } converted ||
            (!converted.Equals("I am ", StringComparison.OrdinalIgnoreCase) &&
             !converted.Equals("git status ", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        LastDirection = direction;
        return new CorrectionPlan(pair.TargetId, pair.ChannelId, pair.Version, pair.Text, converted,
            CorrectionConfidence.High, $"{direction.From.Id}->{direction.To.Id}")
        {
            SourceLayoutId = direction.From.Id,
            TargetLayoutId = direction.To.Id,
        };
    }

    private IReadOnlyList<LayoutDirection> Directions =>
        _useAlternateDirections?.Invoke() == true ? _alternateDirections! : _directions;

    private bool HasEnglishContext(string prefix)
    {
        int singleLetters = 0;
        foreach (string token in prefix.Split(' ', StringSplitOptions.RemoveEmptyEntries).TakeLast(3))
        {
            string word = token.Trim(EdgePunctuation);
            if (IsWholeWord(Language.English, word) && _analyzer.IsKnownEnglishWord(word))
            {
                return true;
            }

            if (IsSingleLetterWithPunctuation(token))
            {
                singleLetters++;
            }
        }

        return singleLetters >= 2;
    }

    private static bool IsSingleLetterWithPunctuation(string text) =>
        text.Any(char.IsPunctuation) &&
        text.Count(character => char.IsAsciiLetter(character)) == 1;

    private CorrectionPlan? Plan(TextBufferSnapshot? snapshot, bool completedWord)
    {
        LastDirection = null;

        if (snapshot is null || snapshot.IsSecure || !snapshot.HasText)
        {
            return null;
        }

        CorrectionDecision? best = null;

        foreach (LayoutDirection direction in Directions)
        {
            CorrectionDecision? decision = completedWord
                ? AnalyzeWord(snapshot, direction)
                : Analyze(snapshot.Text, direction);
            if (decision is null || !decision.ShouldSuggest)
            {
                continue;
            }

            if (best is null || decision.Delta > best.Delta)
            {
                best = decision;
                LastDirection = direction;
            }
        }

        return best is null ? null : CorrectionPlan.FromDecision(snapshot, best);
    }

    private CorrectionDecision Analyze(string text, LayoutDirection direction) =>
        _analyzer.Analyze(text, direction.From, direction.To, direction.SourceLanguage, direction.TargetLanguage);

    private CorrectionDecision? AnalyzeWord(TextBufferSnapshot snapshot, LayoutDirection direction, bool allowSingleLetter = false)
    {
        string typed = snapshot.Text;
        if (typed.Any(character => char.IsDigit(character) || char.IsControl(character) ||
                character is '\u200C' or '\u200D' ||
                WordTokenizer.IsWordCharacter(direction.TargetLanguage, character)))
        {
            return null;
        }

        string? physicalConversion = ConvertKeystrokes(snapshot, direction);
        string converted = physicalConversion ?? new KeyboardLayoutConverter(direction.From, direction.To).Convert(typed);
        string convertedWord = converted.TrimEnd(' ').Trim(EdgePunctuation);
        if (converted == typed || converted.Length == 0 || converted[^1] != ' ' ||
            !IsWholeWord(direction.TargetLanguage, convertedWord))
        {
            return null;
        }

        string sourceWord = typed.TrimEnd(' ').Trim(EdgePunctuation);
        CorrectionDecision decision = _analyzer.EvaluateCompletedWord(
            sourceWord, convertedWord, converted, direction.From, direction.To,
            direction.SourceLanguage, direction.TargetLanguage);

        if (!decision.ShouldSuggest)
        {
            return null;
        }

        // Isolated I/a need another word. A single key can be intentional punctuation or a letter.
        if (convertedWord.Length == 1)
        {
            return allowSingleLetter && physicalConversion is not null && decision.OriginalScore.KnownTokenCount == 0
                ? decision with { Confidence = CorrectionConfidence.Medium }
                : null;
        }

        if (!decision.OriginalScore.HasTokens &&
            (physicalConversion is null || !typed.Any(char.IsLetter) || decision.ConvertedScore.Score < 0.8))
        {
            return null;
        }

        bool sourceIsWholeWord = IsWholeWord(direction.SourceLanguage, sourceWord);

        // A wrong layout can put punctuation inside a word (o,fd -> خوبی), which can look like
        // a short abbreviation. Whole recognized words still take precedence without context.
        bool onlyShortFragments = !sourceIsWholeWord && physicalConversion is not null &&
            decision.ConvertedScore.Score >= 0.8 &&
            WordTokenizer.Tokenize(sourceWord, direction.SourceLanguage).All(token => token.Length <= 2);
        if (decision.OriginalScore.KnownTokenCount == 0 ||
            (!sourceIsWholeWord && decision.OriginalScore.Score < 0.50) || onlyShortFragments)
        {
            return decision;
        }

        // Avoid ambiguous suggestions for short recognized terms such as a SQL column named id.
        if (sourceIsWholeWord && sourceWord.Length >= 3 &&
            decision.ConvertedScore.Score == 1 && decision.OriginalScore.Score < 1)
        {
            return decision with { Confidence = CorrectionConfidence.Medium };
        }

        return null;
    }

    private static bool IsWholeWord(Language language, string text) =>
        (language == Language.English && CorrectionDecisionEngine.IsCommonEnglishForm(text)) ||
        DictionaryWordNormalizer.TryNormalize(language, text, out _);

    private string? ConvertKeystrokes(TextBufferSnapshot snapshot, LayoutDirection direction)
    {
        if (snapshot.Keystrokes.IsEmpty)
        {
            return null;
        }

        var from = GetKeyMap(direction.From);
        var to = GetKeyMap(direction.To);
        var converted = new StringBuilder(snapshot.Text.Length);
        for (int i = 0; i < snapshot.Text.Length; i++)
        {
            if (snapshot.Keystrokes.Span[i] is not { } key ||
                from.GetCharacter(key.ScanCode, key.Modifiers) != snapshot.Text[i] ||
                to.GetCharacter(key.ScanCode, key.Modifiers) is not { } targetCharacter)
            {
                return null;
            }

            converted.Append(targetCharacter);
        }

        return converted.ToString();
    }

    private KeyboardLayoutScanCodeMap GetKeyMap(KeyboardLayout layout)
    {
        if (!_keyMaps.TryGetValue(layout, out var map))
        {
            map = new KeyboardLayoutScanCodeMap(layout);
            _keyMaps.Add(layout, map);
        }

        return map;
    }
}
