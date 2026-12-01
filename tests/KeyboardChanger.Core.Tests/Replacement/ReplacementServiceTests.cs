using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Tests.Replacement;

public class ReplacementServiceTests
{
    private const string Typed = "sghl o,fd";
    private const string Replacement = "سلام خوبی";

    private static (TextBufferManager Buffer, CorrectionPlan Plan, FakeTextInjector Injector, FakeForegroundTargetProvider Targets) Arrange(
        CorrectionConfidence confidence = CorrectionConfidence.High,
        ReplacementOptions? options = null)
    {
        var buffer = new TextBufferManager();
        buffer.SwitchTarget(7);

        foreach (char character in Typed)
        {
            buffer.Apply(new TextEditEvent(TextEditKind.Character, character));
        }

        TextBufferSnapshot snapshot = buffer.Current.Snapshot();
        var plan = new CorrectionPlan(
            snapshot.TargetId,
            snapshot.ChannelId,
            snapshot.Version,
            snapshot.Text,
            Replacement,
            confidence,
            "00000409->00050429");

        var injector = new FakeTextInjector();
        var targets = new FakeForegroundTargetProvider(7);

        return (buffer, plan, injector, targets);
    }

    private static CorrectionPlan WithLayouts(CorrectionPlan plan) =>
        plan with
        {
            SourceLayoutId = "00000409",
            TargetLayoutId = "00050429",
        };

    [Fact]
    public void A_high_confidence_plan_deletes_and_retypes()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.Apply(plan);

        Assert.True(result.Applied);
        Assert.Equal(new[] { "backspace:9", "type" }, injector.Calls);
        Assert.Equal(new[] { Replacement }, injector.TypedTexts);
        Assert.Empty(buffer.Current.Text);
    }

    [Fact]
    public void An_applied_plan_produces_an_undo_entry()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.Apply(plan);

        Assert.NotNull(result.UndoEntry);
        Assert.Equal(7, result.UndoEntry!.TargetId);
        Assert.Equal(Typed, result.UndoEntry.OriginalText);
        Assert.Equal(Replacement, result.UndoEntry.ReplacementText);
        Assert.Equal(buffer.Current.Version, result.UndoEntry.BufferVersionAfterReplacement);
    }

    [Fact]
    public void A_suggestion_is_never_applied()
    {
        var (buffer, plan, injector, targets) = Arrange(CorrectionConfidence.Medium);
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.Apply(plan);

        Assert.Equal(ReplacementOutcome.NotConfident, result.Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void An_accepted_suggestion_is_applied()
    {
        var (buffer, plan, injector, targets) = Arrange(CorrectionConfidence.Medium);
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.ApplySuggestion(plan);

        Assert.True(result.Applied);
        Assert.NotNull(result.UndoEntry);
        Assert.Equal(new[] { "backspace:9", "type" }, injector.Calls);
        Assert.Equal(new[] { Replacement }, injector.TypedTexts);
    }

    [Fact]
    public void An_accepted_suggestion_still_needs_the_current_buffer()
    {
        var (buffer, plan, injector, targets) = Arrange(CorrectionConfidence.Medium);
        buffer.Apply(new TextEditEvent(TextEditKind.Character, 'x'));
        var service = new ReplacementService(buffer, injector, targets);

        Assert.Equal(ReplacementOutcome.Stale, service.ApplySuggestion(plan).Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void No_plan_changes_nothing()
    {
        var (buffer, _, injector, targets) = Arrange();
        var service = new ReplacementService(buffer, injector, targets);

        Assert.Equal(ReplacementOutcome.NotConfident, service.Apply(null).Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void A_stale_buffer_version_is_refused()
    {
        var (buffer, plan, injector, targets) = Arrange();
        buffer.Apply(new TextEditEvent(TextEditKind.Character, 'x'));
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.Apply(plan);

        Assert.Equal(ReplacementOutcome.Stale, result.Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void A_changed_foreground_window_is_refused()
    {
        var (buffer, plan, injector, targets) = Arrange();
        targets.ForegroundTargetId = 8;
        var service = new ReplacementService(buffer, injector, targets);

        Assert.Equal(ReplacementOutcome.TargetChanged, service.Apply(plan).Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void A_secure_field_is_refused()
    {
        var (buffer, plan, injector, targets) = Arrange();
        buffer.Apply(new TextEditEvent(TextEditKind.SecureField, '\0'));
        var service = new ReplacementService(buffer, injector, targets);

        Assert.Equal(ReplacementOutcome.SecureField, service.Apply(plan).Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void A_plan_beyond_the_delete_limit_is_rejected()
    {
        var (buffer, plan, injector, targets) = Arrange(
            options: new ReplacementOptions { MaximumCharactersToDelete = 3 });
        var service = new ReplacementService(buffer, injector, targets, new ReplacementOptions { MaximumCharactersToDelete = 3 });

        Assert.Equal(ReplacementOutcome.Rejected, service.Apply(plan).Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void A_failed_injection_reports_failure_and_clears_the_buffer()
    {
        var (buffer, plan, injector, targets) = Arrange();
        injector.Failure = new TextInjectionException("SendInput was blocked");
        var service = new ReplacementService(buffer, injector, targets);

        ReplacementResult result = service.Apply(plan);

        Assert.Equal(ReplacementOutcome.Failed, result.Outcome);
        Assert.Null(result.UndoEntry);
        Assert.Empty(buffer.Current.Text);
    }

    [Fact]
    public void An_applied_plan_switches_the_window_to_the_corrected_layout()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var switcher = new FakeInputLanguageSwitcher();
        var service = new ReplacementService(buffer, injector, targets, languageSwitcher: switcher);

        ReplacementResult result = service.Apply(WithLayouts(plan));

        Assert.True(result.Applied);
        Assert.Equal(new[] { ("00050429", 7L) }, switcher.Switches);
        Assert.Equal("00000409", result.UndoEntry!.SourceLayoutId);
    }

    [Fact]
    public void A_refused_layout_switch_keeps_the_applied_replacement()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var switcher = new FakeInputLanguageSwitcher { Result = false };
        var service = new ReplacementService(buffer, injector, targets, languageSwitcher: switcher);

        ReplacementResult result = service.Apply(WithLayouts(plan));

        Assert.True(result.Applied);
        Assert.NotNull(result.UndoEntry);
        Assert.Equal(new[] { "backspace:9", "type" }, injector.Calls);
    }

    [Fact]
    public void A_plan_without_a_target_layout_never_switches()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var switcher = new FakeInputLanguageSwitcher();
        var service = new ReplacementService(buffer, injector, targets, languageSwitcher: switcher);

        Assert.True(service.Apply(plan).Applied);
        Assert.Empty(switcher.Switches);
    }

    [Fact]
    public void A_failed_switch_never_happens_before_the_text_is_typed()
    {
        var (buffer, plan, injector, targets) = Arrange();
        var switcher = new FakeInputLanguageSwitcher();
        injector.Failure = new TextInjectionException("SendInput was blocked");
        var service = new ReplacementService(buffer, injector, targets, languageSwitcher: switcher);

        Assert.Equal(ReplacementOutcome.Failed, service.Apply(WithLayouts(plan)).Outcome);
        Assert.Empty(switcher.Switches);
    }

    [Fact]
    public void Invalid_options_are_rejected()
    {
        var (buffer, _, injector, targets) = Arrange();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ReplacementService(buffer, injector, targets, new ReplacementOptions { MaximumCharactersToDelete = 0 }));
    }
}
