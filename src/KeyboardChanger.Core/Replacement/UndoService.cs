using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// Single-step undo for the last replacement, exposed on <see cref="Hotkey"/> (Ctrl+Alt+Z by
/// default). Undo refuses to run when the target window changed or text was typed after the
/// replacement, because backspacing the replacement length would then delete the wrong text.
/// </summary>
public sealed class UndoService
{
    private readonly TextBufferManager _buffer;
    private readonly ITextInjector _injector;
    private readonly IForegroundTargetProvider _targets;
    private readonly IInputLanguageSwitcher? _switcher;
    private UndoEntry? _entry;

    public UndoService(
        TextBufferManager buffer,
        ITextInjector injector,
        IForegroundTargetProvider targets,
        KeyboardShortcut? hotkey = null,
        IInputLanguageSwitcher? languageSwitcher = null)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        _injector = injector ?? throw new ArgumentNullException(nameof(injector));
        _targets = targets ?? throw new ArgumentNullException(nameof(targets));

        Hotkey = hotkey ?? KeyboardShortcut.UndoDefault;
        _switcher = languageSwitcher;
    }

    /// <summary>The gesture that triggers undo.</summary>
    public KeyboardShortcut Hotkey { get; }

    public bool IsAvailable => _entry is not null;

    public UndoEntry? Entry => _entry;

    /// <summary>Remembers a replacement as the current undo step, replacing any earlier one.</summary>
    public void Record(UndoEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entry = entry;
    }

    public UndoResult Undo()
    {
        UndoEntry? entry = _entry;

        if (entry is null)
        {
            return new UndoResult(UndoOutcome.NothingToUndo);
        }

        if (_targets.ForegroundTargetId != entry.TargetId)
        {
            return new UndoResult(UndoOutcome.TargetChanged, entry);
        }

        if (_buffer.Current.Id != entry.ChannelId ||
            _buffer.Current.Version != entry.BufferVersionAfterReplacement)
        {
            return new UndoResult(UndoOutcome.BufferMoved, entry);
        }

        try
        {
            _injector.ReplaceSuffix(entry.ReplacementText, entry.OriginalText);
        }
        catch (TextInjectionException exception)
        {
            _buffer.Reset();
            return new UndoResult(UndoOutcome.Failed, entry, exception.Message);
        }

        // Undo also puts the layout back, because the restored text is in the language that was
        // typed before the correction switched the window.
        if (_switcher is not null && entry.SourceLayoutId is not null)
        {
            _switcher.TrySwitchTo(entry.SourceLayoutId, entry.TargetId);
        }

        _entry = null;
        _buffer.Reset();

        return new UndoResult(UndoOutcome.Undone, entry);
    }

    /// <summary>
    /// Handles one raw key event. Returns true when the event was the undo gesture, so the caller
    /// can suppress it. Modifiers must come from the same tracker that drives the monitor.
    /// </summary>
    public bool TryHandleKey(RawKeyboardEvent raw, KeyboardModifiers modifiers, out UndoResult result)
    {
        result = new UndoResult(UndoOutcome.NothingToUndo);

        if (raw.IsInjected || !raw.IsKeyDown || !Hotkey.Matches(raw.VirtualKey, modifiers))
        {
            return false;
        }

        result = Undo();
        return true;
    }
}
