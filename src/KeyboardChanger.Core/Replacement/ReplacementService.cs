using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// Applies a high-confidence plan to the focused control: re-checks the target window, the field
/// and the buffer version, then deletes the tracked phrase and types the replacement. The caller
/// owns the returned undo entry.
/// </summary>
public sealed class ReplacementService
{
    private readonly TextBufferManager _buffer;
    private readonly ITextInjector _injector;
    private readonly IForegroundTargetProvider _targets;
    private readonly ReplacementOptions _options;
    private readonly IInputLanguageSwitcher? _switcher;

    public ReplacementService(
        TextBufferManager buffer,
        ITextInjector injector,
        IForegroundTargetProvider targets,
        ReplacementOptions? options = null,
        IInputLanguageSwitcher? languageSwitcher = null)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        _injector = injector ?? throw new ArgumentNullException(nameof(injector));
        _targets = targets ?? throw new ArgumentNullException(nameof(targets));

        _options = options ?? ReplacementOptions.Default;
        _options.Validate();
        _switcher = languageSwitcher;
    }

    public ReplacementResult Apply(CorrectionPlan? plan) => Apply(plan, allowUserAcceptedSuggestion: false);

    // A low-level hook receives the Space key before the editor does. The replacement supplies
    // that space itself, and the caller suppresses the original key after a successful injection.
    internal ReplacementResult ApplyBeforeSpace(CorrectionPlan plan) =>
        Apply(plan, allowUserAcceptedSuggestion: false, pendingSpace: true);

    /// <summary>
    /// Applies a plan the user explicitly accepted in the suggestion window. A medium-confidence
    /// plan becomes applicable, but every other safety check (target, field, buffer version, size)
    /// still runs, because the text may have moved on while the suggestion was on screen.
    /// </summary>
    public ReplacementResult ApplySuggestion(CorrectionPlan? plan) =>
        Apply(plan, allowUserAcceptedSuggestion: true);

    private ReplacementResult Apply(CorrectionPlan? plan, bool allowUserAcceptedSuggestion, bool pendingSpace = false)
    {
        if (plan is null || (!plan.ShouldApply && !(allowUserAcceptedSuggestion && plan.ShouldSuggest)))
        {
            return new ReplacementResult(ReplacementOutcome.NotConfident, plan);
        }

        if (_targets.ForegroundTargetId != plan.TargetId)
        {
            return new ReplacementResult(ReplacementOutcome.TargetChanged, plan);
        }

        if (_buffer.Current.IsSecure)
        {
            return new ReplacementResult(ReplacementOutcome.SecureField, plan);
        }

        if (_buffer.Current.Id != plan.ChannelId || _buffer.Current.Version != plan.BufferVersion ||
            !_buffer.Current.Text.EndsWith(plan.TypedText, StringComparison.Ordinal))
        {
            return new ReplacementResult(ReplacementOutcome.Stale, plan);
        }

        int charactersToDelete = plan.CharactersToDelete - (pendingSpace ? 1 : 0);
        if (charactersToDelete > _options.MaximumCharactersToDelete)
        {
            return new ReplacementResult(
                ReplacementOutcome.Rejected,
                plan,
                Detail: $"The plan would delete {charactersToDelete} characters.");
        }

        try
        {
            _injector.ReplaceSuffix(plan.TypedText[..charactersToDelete], plan.ReplacementText);
        }
        catch (TextInjectionException exception)
        {
            // The field may be half-edited now, so the buffer must not be trusted either way.
            _buffer.Reset();
            return new ReplacementResult(ReplacementOutcome.Failed, plan, Detail: exception.Message);
        }

        // The replacement is in the target language, so the layout has to follow it: otherwise the
        // very next keystroke is typed in the layout that produced the wrong text. A refused switch
        // never undoes a replacement that is already in the field.
        if (_switcher is not null && plan.TargetLayoutId is not null)
        {
            _switcher.TrySwitchTo(plan.TargetLayoutId, plan.TargetId);
        }

        // Our own keystrokes are invisible to the buffer, so start a fresh one for what comes next.
        _buffer.Reset();

        var undo = new UndoEntry(
            plan.TargetId,
            plan.ChannelId,
            plan.TypedText,
            plan.ReplacementText,
            _buffer.Current.Version,
            plan.SourceLayoutId);

        return new ReplacementResult(ReplacementOutcome.Applied, plan, undo);
    }
}
