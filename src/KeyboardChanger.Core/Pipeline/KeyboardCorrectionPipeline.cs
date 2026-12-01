using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Pipeline;

/// <summary>
/// The composition root of the input side: it wires the keyboard monitor, the correction
/// planner, the replacement service and the undo service into one running pipeline.
/// </summary>
/// <remarks>
/// Everything the pipeline touches is injected, including the event source, the scancode map,
/// the field probe, the injector and the foreground target provider, so the whole flow is
/// unit-testable without a real hook. The pipeline never logs or stores the typed text beyond
/// the live buffer, and it skips secure fields entirely because the monitor does not publish them.
/// </remarks>
public sealed class KeyboardCorrectionPipeline : IDisposable
{
    private readonly IKeyboardEventSource _source;
    private readonly UndoService _undo;

    private bool _started;
    private bool _disposed;
    private bool _undoPending;
    private bool _undoKeyDown;

    public KeyboardCorrectionPipeline(
        IKeyboardEventSource source,
        IScanCodeCharacterMap map,
        IFieldSecurityProbe probe,
        CorrectionPlanner planner,
        ITextInjector injector,
        IForegroundTargetProvider targets,
        TextBufferOptions? bufferOptions = null,
        ReplacementOptions? replacementOptions = null,
        KeyboardShortcut? undoHotkey = null,
        IInputLanguageSwitcher? languageSwitcher = null)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        Planner = planner ?? throw new ArgumentNullException(nameof(planner));

        Monitor = new KeyboardMonitor(source, map, probe, bufferOptions);
        Replacement = new ReplacementService(
            Monitor.Buffer,
            injector,
            targets,
            replacementOptions,
            languageSwitcher);
        _undo = new UndoService(Monitor.Buffer, injector, targets, undoHotkey, languageSwitcher);
    }

    public KeyboardMonitor Monitor { get; }

    public CorrectionPlanner Planner { get; }

    public ReplacementService Replacement { get; }

    public UndoService Undo => _undo;

    /// <summary>The latest buffer snapshot the monitor published.</summary>
    public TextBufferSnapshot? LastSnapshot { get; private set; }

    /// <summary>The last plan, including plans that were only suggestions.</summary>
    public CorrectionPlan? LastPlan { get; private set; }

    /// <summary>The outcome of the last attempt to apply a plan.</summary>
    public ReplacementResult? LastReplacement { get; private set; }

    /// <summary>The outcome of the last undo keystroke.</summary>
    public UndoResult? LastUndo { get; private set; }

    /// <summary>
    /// Raised for a plan that is worth offering but not worth applying (medium confidence), so a
    /// shell can show a suggestion window. Raised only when <see cref="CorrectionPlan.ShouldSuggest"/>
    /// is true and the plan is not applied automatically.
    /// </summary>
    public event EventHandler<CorrectionPlan>? SuggestionAvailable;

    /// <summary>Raised for every attempt to apply a plan, automatic or user-accepted.</summary>
    public event EventHandler<ReplacementResult>? ReplacementCompleted;

    /// <summary>Raised whenever the undo gesture was recognised, whatever the outcome.</summary>
    public event EventHandler<UndoResult>? UndoCompleted;

    public bool IsRunning => _started;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        ObjectDisposedException.ThrowIf(_disposed, this);

        // Recognize the shortcut before the monitor and wait for it to observe modifier release.
        _source.KeyEvent += OnKeyEventBeforeMonitor;
        Monitor.BufferChanged += OnBufferChanged;
        Monitor.SpaceTyped += OnSpaceTyped;
        Monitor.Start();
        _source.KeyEvent += OnKeyEventAfterMonitor;
        _started = true;
    }

    public void Stop()
    {
        if (!_started)
        {
            return;
        }

        Monitor.Stop();
        Monitor.BufferChanged -= OnBufferChanged;
        Monitor.SpaceTyped -= OnSpaceTyped;
        _source.KeyEvent -= OnKeyEventBeforeMonitor;
        _source.KeyEvent -= OnKeyEventAfterMonitor;
        _undoPending = false;
        _undoKeyDown = false;
        _started = false;
    }

    /// <summary>Seeds the modifier state, e.g. with the real keyboard state after the hook starts.</summary>
    public void ResetModifiers(KeyboardModifiers modifiers) => Monitor.ResetModifiers(modifiers);

    /// <summary>
    /// Applies a suggestion the user explicitly accepted. The plan still has to match the live
    /// buffer, target window and field, exactly like an automatic replacement.
    /// </summary>
    public ReplacementResult ApplySuggestion(CorrectionPlan? plan)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        ReplacementResult result = Replacement.ApplySuggestion(plan);
        LastReplacement = result;
        ReplacementCompleted?.Invoke(this, result);

        if (result.Applied && result.UndoEntry is not null)
        {
            _undo.Record(result.UndoEntry);
        }

        return result;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        Monitor.Dispose();
        _disposed = true;
    }

    private void OnKeyEventBeforeMonitor(object? sender, RawKeyboardEvent raw)
    {
        if (raw.IsInjected || raw.VirtualKey != _undo.Hotkey.VirtualKey)
        {
            return;
        }

        if (_undoKeyDown)
        {
            raw.Handled = true;
            _undoKeyDown = raw.IsKeyDown;
            return;
        }

        if (raw.IsKeyDown && _undo.Hotkey.Matches(raw.VirtualKey, Monitor.Modifiers))
        {
            if (_undo.IsAvailable)
            {
                _undoKeyDown = true;
                _undoPending = true;
                raw.Handled = true;
            }
            else
            {
                CompleteUndo();
            }
        }
    }

    private void OnKeyEventAfterMonitor(object? sender, RawKeyboardEvent raw)
    {
        // Backspace with Ctrl or Alt held can delete a whole word or invoke an app shortcut.
        if (_undoPending && !raw.IsInjected && (Monitor.Modifiers & ~KeyboardModifiers.CapsLock) == 0)
        {
            _undoPending = false;
            CompleteUndo();
        }
    }

    private void CompleteUndo()
    {
        UndoResult result = _undo.Undo();
        LastUndo = result;
        UndoCompleted?.Invoke(this, result);

        if (result.Succeeded)
        {
            // The buffer was reset to the text the user typed again, so the old plan is spent.
            LastPlan = null;
            LastReplacement = null;
        }
    }

    private void OnBufferChanged(object? sender, TextBufferSnapshot snapshot)
    {
        LastSnapshot = snapshot;
        LastPlan = null;
    }

    private void OnSpaceTyped(object? sender, RawKeyboardEvent raw)
    {
        TextBufferSnapshot snapshot = Monitor.Buffer.Current.SnapshotWithKeystrokes();
        CorrectionPlan? plan = Planner.PlanCompletedWord(snapshot);
        LastPlan = plan;

        // Only a high-confidence plan is applied. Medium ones are offered to the user through the
        // suggestion event; low confidence never even produces a plan.
        if (plan is null)
        {
            return;
        }

        if (!plan.ShouldApply)
        {
            SuggestionAvailable?.Invoke(this, plan);
            return;
        }

        ReplacementResult result = Replacement.ApplyBeforeSpace(plan);
        raw.Handled = result.Applied;
        LastReplacement = result;
        ReplacementCompleted?.Invoke(this, result);

        if (result.Applied && result.UndoEntry is not null)
        {
            _undo.Record(result.UndoEntry);
        }
    }
}
