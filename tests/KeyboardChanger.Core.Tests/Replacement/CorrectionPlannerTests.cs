using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Tests.Replacement;

public class CorrectionPlannerTests
{
    private static readonly StubTierProvider English = new(("the", 1), ("world", 2));
    private static readonly StubTierProvider Persian = new(("سلام", 1), ("خوبی", 2));

    private static TextBufferSnapshot Snapshot(string text, bool secure = false) =>
        new("target:7", 7, text, 3, secure);

    private static CorrectionPlanner Planner(CorrectionDecisionOptions? options = null) =>
        new(
            new CorrectionAnalyzer(new CorrectionDecisionEngine(StubTierProvider.Engine(English, Persian), options)),
            LayoutDirection.EnglishPersianPairs());

    [Fact]
    public void A_persian_phrase_typed_with_the_english_layout_is_corrected()
    {
        CorrectionPlan? plan = Planner().Plan(Snapshot("sghl o,fd"));

        Assert.NotNull(plan);
        Assert.Equal("سلام خوبی", plan!.ReplacementText);
        Assert.Equal("sghl o,fd", plan.TypedText);
        Assert.Equal(9, plan.CharactersToDelete);
        Assert.Equal(7, plan.TargetId);
        Assert.Equal("00000409->00050429", plan.LayoutPairId);
        Assert.Equal("00000409", plan.SourceLayoutId);
        Assert.Equal("00050429", plan.TargetLayoutId);
        Assert.True(plan.ShouldApply);
    }

    [Fact]
    public void Symbols_typed_with_the_phrase_survive_the_correction()
    {
        CorrectionPlan? plan = Planner().Plan(Snapshot("sghl o,fd * / - + ."));

        Assert.NotNull(plan);
        Assert.Equal("سلام خوبی * / - + .", plan!.ReplacementText);
        Assert.Equal(plan.TypedText.Length, plan.CharactersToDelete);
    }

    [Fact]
    public void Correct_persian_text_is_left_alone()
    {
        Assert.Null(Planner().Plan(Snapshot("سلام خوبی")));
    }

    [Fact]
    public void Correct_english_text_is_left_alone()
    {
        Assert.Null(Planner().Plan(Snapshot("the world")));
    }

    [Fact]
    public void A_secure_buffer_never_produces_a_plan()
    {
        Assert.Null(Planner().Plan(Snapshot("sghl o,fd", secure: true)));
    }

    [Fact]
    public void An_empty_buffer_never_produces_a_plan()
    {
        Assert.Null(Planner().Plan(Snapshot(string.Empty)));
    }

    [Fact]
    public void A_null_snapshot_never_produces_a_plan()
    {
        Assert.Null(Planner().Plan(null));
    }

    [Fact]
    public void A_single_word_never_produces_a_plan()
    {
        Assert.Null(Planner().Plan(Snapshot("sghl")));
    }

    [Fact]
    public void A_plan_carries_the_snapshot_identity()
    {
        CorrectionPlan plan = Planner().Plan(Snapshot("sghl o,fd"))!;

        Assert.Equal("target:7", plan.ChannelId);
        Assert.Equal(3, plan.BufferVersion);
    }

    [Fact]
    public void A_moderate_improvement_is_only_suggested()
    {
        var options = new CorrectionDecisionOptions
        {
            HighConfidenceDelta = 0.95,
            HighConfidenceMinimumScore = 0.95,
            MediumConfidenceDelta = 0.10,
            MediumConfidenceMinimumScore = 0.30,
        };

        CorrectionPlan? plan = Planner(options).Plan(Snapshot("sghl o,fd"));

        Assert.NotNull(plan);
        Assert.Equal(CorrectionConfidence.Medium, plan!.Confidence);
        Assert.True(plan.ShouldSuggest);
        Assert.False(plan.ShouldApply);
    }

    [Fact]
    public void Directions_are_required()
    {
        var analyzer = new CorrectionAnalyzer(
            new CorrectionDecisionEngine(StubTierProvider.Engine(English, Persian)));

        Assert.Throws<ArgumentException>(() => new CorrectionPlanner(analyzer, Array.Empty<LayoutDirection>()));
    }

    [Fact]
    public void The_embedded_planner_corrects_the_real_english_persian_pair()
    {
        CorrectionPlanner planner = CorrectionPlanner.ForEmbeddedLayouts();

        CorrectionPlan? plan = planner.Plan(Snapshot("sghl o,fd"));

        Assert.NotNull(plan);
        Assert.Equal("سلام خوبی", plan!.ReplacementText);
        Assert.True(plan.ShouldApply);
        Assert.NotNull(planner.LastDirection);
        Assert.Equal("US English", planner.LastDirection!.From.Name);
    }
}
