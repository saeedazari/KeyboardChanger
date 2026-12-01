using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Tests.Replacement;

public class UndoServiceTests
{
    private const string Typed = "sghl o,fd";
    private const string Replacement = "سلام خوبی";

    private static (TextBufferManager Buffer, FakeTextInjector Injector, FakeForegroundTargetProvider Targets) Arrange()
    {
        var buffer = new TextBufferManager();
        buffer.SwitchTarget(7);
        return (buffer, new FakeTextInjector(), new FakeForegroundTargetProvider(7));
    }

    /// <summary>Runs a replacement through the real service so the undo entry is genuine.</summary>
    private static (TextBufferManager Buffer, FakeTextInjector Injector, FakeForegroundTargetProvider Targets, UndoEntry Entry) AfterReplacement()
    {
        var (buffer, injector, targets) = Arrange();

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
            CorrectionConfidence.High,
            "00000409->00050429");

        ReplacementResult result = new ReplacementService(buffer, injector, targets).Apply(plan);
        Assert.True(result.Applied);
        injector.Calls.Clear();
        injector.TypedTexts.Clear();

        return (buffer, injector, targets, result.UndoEntry!);
    }

    [Fact]
    public void Undo_restores_the_typed_text()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        UndoResult result = undo.Undo();

        Assert.True(result.Succeeded);
        Assert.Equal(new[] { "backspace:9", "type" }, injector.Calls);
        Assert.Equal(new[] { Typed }, injector.TypedTexts);
        Assert.Equal(string.Empty, buffer.Current.Text);
        Assert.False(undo.IsAvailable);
    }

    [Fact]
    public void Undo_puts_the_layout_back_to_the_one_the_text_was_typed_in()
    {
        var (buffer, injector, targets) = Arrange();
        var switcher = new FakeInputLanguageSwitcher();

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
            CorrectionConfidence.High,
            "00000409->00050429")
        {
            SourceLayoutId = "00000409",
            TargetLayoutId = "00050429",
        };

        ReplacementResult applied = new ReplacementService(
            buffer,
            injector,
            targets,
            languageSwitcher: switcher).Apply(plan);

        Assert.True(applied.Applied);
        Assert.Equal(new[] { ("00050429", 7L) }, switcher.Switches);

        var undo = new UndoService(buffer, injector, targets, languageSwitcher: switcher);
        undo.Record(applied.UndoEntry!);

        Assert.True(undo.Undo().Succeeded);
        Assert.Equal(new[] { ("00050429", 7L), ("00000409", 7L) }, switcher.Switches);
    }

    [Fact]
    public void Undo_without_a_replacement_does_nothing()
    {
        var (buffer, injector, targets) = Arrange();
        var undo = new UndoService(buffer, injector, targets);

        UndoResult result = undo.Undo();

        Assert.Equal(UndoOutcome.NothingToUndo, result.Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void Undo_refuses_after_more_typing()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        buffer.Apply(new TextEditEvent(TextEditKind.Character, 'x'));

        UndoResult result = undo.Undo();

        Assert.Equal(UndoOutcome.BufferMoved, result.Outcome);
        Assert.Empty(injector.Calls);
        Assert.True(undo.IsAvailable);
    }

    [Fact]
    public void Undo_refuses_when_the_foreground_window_changed()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);
        targets.ForegroundTargetId = 8;

        Assert.Equal(UndoOutcome.TargetChanged, undo.Undo().Outcome);
        Assert.Empty(injector.Calls);
    }

    [Fact]
    public void Undo_reports_injection_failures()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);
        injector.Failure = new TextInjectionException("SendInput was blocked");

        Assert.Equal(UndoOutcome.Failed, undo.Undo().Outcome);
        Assert.Equal(string.Empty, buffer.Current.Text);
    }

    [Fact]
    public void The_undo_hotkey_runs_the_undo()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        var key = new RawKeyboardEvent(0x5A, 0x2C, IsKeyDown: true, IsInjected: false, TargetId: 7);
        bool handled = undo.TryHandleKey(key, KeyboardModifiers.Control | KeyboardModifiers.Alt, out UndoResult result);

        Assert.True(handled);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void The_hotkey_needs_exactly_its_modifiers()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        var key = new RawKeyboardEvent(0x5A, 0x2C, IsKeyDown: true, IsInjected: false, TargetId: 7);
        bool handled = undo.TryHandleKey(
            key,
            KeyboardModifiers.Control | KeyboardModifiers.Alt | KeyboardModifiers.Shift,
            out _);

        Assert.False(handled);
        Assert.True(undo.IsAvailable);
    }

    [Fact]
    public void Injected_keystrokes_never_trigger_undo()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        var key = new RawKeyboardEvent(0x5A, 0x2C, IsKeyDown: true, IsInjected: true, TargetId: 7);
        bool handled = undo.TryHandleKey(key, KeyboardModifiers.Control | KeyboardModifiers.Alt, out _);

        Assert.False(handled);
        Assert.True(undo.IsAvailable);
    }

    [Fact]
    public void Key_up_events_never_trigger_undo()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets);
        undo.Record(entry);

        var key = new RawKeyboardEvent(0x5A, 0x2C, IsKeyDown: false, IsInjected: false, TargetId: 7);
        bool handled = undo.TryHandleKey(key, KeyboardModifiers.Control | KeyboardModifiers.Alt, out _);

        Assert.False(handled);
    }

    [Fact]
    public void The_hotkey_is_configurable()
    {
        var (buffer, injector, targets, entry) = AfterReplacement();
        var undo = new UndoService(buffer, injector, targets, new KeyboardShortcut(0x59, KeyboardModifiers.Control));
        undo.Record(entry);

        var wrongKey = new RawKeyboardEvent(0x5A, 0x2C, IsKeyDown: true, IsInjected: false, TargetId: 7);
        Assert.False(undo.TryHandleKey(wrongKey, KeyboardModifiers.Control, out _));

        var rightKey = new RawKeyboardEvent(0x59, 0x2C, IsKeyDown: true, IsInjected: false, TargetId: 7);
        Assert.True(undo.TryHandleKey(rightKey, KeyboardModifiers.Control, out UndoResult result));
        Assert.True(result.Succeeded);
    }
}
