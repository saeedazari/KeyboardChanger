using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Tests;

public sealed class CorrectionDecisionEngineTests
{
    private static readonly StubTierProvider English = new(("the", 1), ("world", 2), ("hello", 1));
    private static readonly StubTierProvider Persian = new(("سلام", 1), ("خوبی", 2));

    private static CorrectionDecisionEngine Engine(CorrectionDecisionOptions? options = null) =>
        new(StubTierProvider.Engine(English, Persian), options);

    [Fact]
    public void Null_candidate_changes_nothing()
    {
        CorrectionDecision decision = Engine().Decide("the world", Language.English, null);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
        Assert.Null(decision.Candidate);
        Assert.False(decision.ShouldSuggest);
    }

    [Fact]
    public void A_clearly_better_conversion_is_applied()
    {
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");

        CorrectionDecision decision = Engine().Decide("qqq zzz", Language.English, candidate);

        Assert.Equal(CorrectionConfidence.High, decision.Confidence);
        Assert.True(decision.ShouldApply);
        Assert.Equal("hello world", decision.SuggestedText);
        Assert.Equal(1.8 / 2, decision.ConvertedScore.Score, 10);
        Assert.Equal(0, decision.OriginalScore.Score);
    }

    [Fact]
    public void One_word_texts_are_never_corrected()
    {
        var candidate = new CorrectionCandidate("hello", Language.English, "en->en");

        CorrectionDecision decision = Engine().Decide("qqq", Language.English, candidate);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
        Assert.Null(decision.SuggestedText);
    }

    [Fact]
    public void A_conversion_that_does_not_beat_the_typed_text_changes_nothing()
    {
        var candidate = new CorrectionCandidate("qqq zzz", Language.English, "en->en");

        CorrectionDecision decision = Engine().Decide("the world", Language.English, candidate);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
        Assert.Null(decision.Candidate);
        Assert.True(decision.Delta < 0);
    }

    [Fact]
    public void A_moderate_improvement_is_only_suggested()
    {
        var options = new CorrectionDecisionOptions
        {
            HighConfidenceDelta = 0.95,
            MediumConfidenceDelta = 0.10,
            HighConfidenceMinimumScore = 0.95,
            MediumConfidenceMinimumScore = 0.30,
        };
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");

        CorrectionDecision decision = Engine(options).Decide("qqq zzz", Language.English, candidate);

        Assert.Equal(CorrectionConfidence.Medium, decision.Confidence);
        Assert.True(decision.ShouldSuggest);
        Assert.False(decision.ShouldApply);
        Assert.Equal("hello world", decision.SuggestedText);
    }

    [Fact]
    public void A_delta_below_the_medium_threshold_changes_nothing()
    {
        var options = new CorrectionDecisionOptions { MediumConfidenceDelta = 0.5, HighConfidenceDelta = 0.9 };
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");

        // The typed text scores 0.5, the candidate 0.9, so the delta is 0.4.
        CorrectionDecision decision = Engine(options).Decide("the zzz", Language.English, candidate);

        Assert.Equal(0.4, decision.Delta, 10);
        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
    }

    [Fact]
    public void The_high_threshold_is_inclusive()
    {
        var options = new CorrectionDecisionOptions
        {
            HighConfidenceDelta = 0.4,
            HighConfidenceMinimumScore = 0,
            MediumConfidenceMinimumScore = 0,
        };
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");

        CorrectionDecision decision = Engine(options).Decide("the zzz", Language.English, candidate);

        Assert.Equal(0.4, decision.Delta, 10);
        Assert.Equal(CorrectionConfidence.High, decision.Confidence);
    }

    [Fact]
    public void A_converted_text_below_the_score_floor_is_not_applied()
    {
        var options = new CorrectionDecisionOptions { HighConfidenceMinimumScore = 0.95 };
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");

        CorrectionDecision decision = Engine(options).Decide("qqq zzz", Language.English, candidate);

        Assert.NotEqual(CorrectionConfidence.High, decision.Confidence);
        Assert.False(decision.ShouldApply);
    }

    [Fact]
    public void Best_candidate_wins_and_empty_sequences_change_nothing()
    {
        var weak = new CorrectionCandidate("the zzz", Language.English, "weak");
        var strong = new CorrectionCandidate("hello world", Language.English, "strong");

        CorrectionDecision best = Engine().DecideBest("qqq zzz", Language.English, new[] { weak, strong });
        Assert.Equal("strong", best.Candidate!.LayoutPairId);

        CorrectionDecision none = Engine().DecideBest("qqq zzz", Language.English, Array.Empty<CorrectionCandidate>());
        Assert.Equal(CorrectionConfidence.None, none.Confidence);
    }

    [Fact]
    public void Decisions_are_pure_and_repeatable()
    {
        var candidate = new CorrectionCandidate("hello world", Language.English, "en->en");
        CorrectionDecisionEngine engine = Engine();

        CorrectionDecision first = engine.Decide("qqq zzz", Language.English, candidate);
        CorrectionDecision second = engine.Decide("qqq zzz", Language.English, candidate);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Inverted_thresholds_are_rejected()
    {
        var options = new CorrectionDecisionOptions { MediumConfidenceDelta = 0.5, HighConfidenceDelta = 0.2 };

        Assert.Throws<ArgumentException>(() => options.Validate());
        Assert.Throws<ArgumentException>(() => new CorrectionDecisionEngine(StubTierProvider.Engine(English, Persian), options));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.5)]
    public void Out_of_range_thresholds_are_rejected(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new CorrectionDecisionOptions { HighConfidenceMinimumScore = value }.Validate());
    }
}

public sealed class CorrectionAnalyzerTests
{
    private static readonly LanguageScoringEngine Scoring = LanguageScoringEngine.ForEmbeddedDictionaries();
    private static readonly CorrectionAnalyzer Analyzer = new(new CorrectionDecisionEngine(Scoring));

    [Fact]
    public void Text_typed_with_the_wrong_layout_is_corrected_by_key_position()
    {
        // "sghl o,fd" typed on the US layout while the Persian layout was selected.
        CorrectionDecision decision = Analyzer.Analyze(
            "sghl o,fd",
            KeyboardLayouts.UsEnglish,
            KeyboardLayouts.PersianStandard,
            Language.English,
            Language.Persian);

        Assert.True(decision.ShouldApply, $"Confidence was {decision.Confidence}, delta {decision.Delta}.");
        Assert.Equal("سلام خوبی", decision.Candidate!.ConvertedText);
        Assert.Equal("00000409->00050429", decision.Candidate.LayoutPairId);
    }

    [Fact]
    public void Correct_persian_text_is_left_alone()
    {
        CorrectionDecision decision = Analyzer.Analyze(
            "سلام خوبی",
            KeyboardLayouts.PersianStandard,
            KeyboardLayouts.UsEnglish,
            Language.Persian,
            Language.English);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
        Assert.Null(decision.SuggestedText);
    }

    [Fact]
    public void Correct_english_text_is_left_alone()
    {
        CorrectionDecision decision = Analyzer.Analyze(
            "hello world",
            KeyboardLayouts.UsEnglish,
            KeyboardLayouts.PersianStandard,
            Language.English,
            Language.Persian);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
    }

    [Fact]
    public void Text_the_source_layout_cannot_type_produces_no_candidate()
    {
        CorrectionDecision decision = Analyzer.Analyze(
            "سلام خوبی",
            KeyboardLayouts.UsEnglish,
            KeyboardLayouts.PersianStandard,
            Language.Persian,
            Language.Persian);

        Assert.Equal(CorrectionConfidence.None, decision.Confidence);
        Assert.Null(decision.Candidate);
    }
}
