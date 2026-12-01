namespace KeyboardChanger.Core.Input;

/// <summary>
/// Turns raw key events into buffer edits. Pure logic: the hook, the layout lookup and the
/// field probe are all injected, which keeps this class unit-testable.
/// </summary>
public sealed class KeyboardMonitor : IDisposable
{
    private readonly IKeyboardEventSource _source;
    private readonly IScanCodeCharacterMap _map;
    private readonly IFieldSecurityProbe _probe;
    private readonly TextBufferOptions _options;
    private readonly ModifierTracker _modifiers = new();

    private bool _started;
    private bool _disposed;
    private bool _spaceKeyDownHandled;

    public KeyboardMonitor(
        IKeyboardEventSource source,
        IScanCodeCharacterMap map,
        IFieldSecurityProbe probe,
        TextBufferOptions? options = null)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _map = map ?? throw new ArgumentNullException(nameof(map));
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));

        _options = options ?? new TextBufferOptions();
        _options.Validate();

        Buffer = new TextBufferManager(_options);
    }

    public TextBufferManager Buffer { get; }

    public KeyboardModifiers Modifiers => _modifiers.Current;

    /// <summary>Raised after every buffer change. Secure channels are never published.</summary>
    public event EventHandler<TextBufferSnapshot>? BufferChanged;

    /// <summary>Raised while Windows is still deciding whether to deliver the Space key.</summary>
    public event EventHandler<RawKeyboardEvent>? SpaceTyped;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _source.KeyEvent += OnKeyEvent;
        _source.BoundaryDetected += OnBoundaryDetected;
        _source.Start();
        _started = true;
    }

    public void Stop()
    {
        if (!_started)
        {
            return;
        }

        _source.Stop();
        _source.KeyEvent -= OnKeyEvent;
        _source.BoundaryDetected -= OnBoundaryDetected;
        _spaceKeyDownHandled = false;
        _started = false;
    }

    /// <summary>Seeds modifier state, e.g. with the real keyboard state right after the hook is installed.</summary>
    public void ResetModifiers(KeyboardModifiers modifiers) => _modifiers.Reset(modifiers);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _source.Dispose();
        _disposed = true;
    }

    private void OnKeyEvent(object? sender, RawKeyboardEvent raw)
    {
        // Our own injected keystrokes (Phase 5) and any other automation must never feed the buffer.
        if (raw.IsInjected || raw.Handled)
        {
            return;
        }

        if (_modifiers.Apply(raw.VirtualKey, raw.IsKeyDown))
        {
            return;
        }

        if (raw.VirtualKey == VirtualKeys.Space)
        {
            raw.Handled = !raw.IsKeyDown && _spaceKeyDownHandled;
            _spaceKeyDownHandled = false;
        }

        if (!raw.IsKeyDown)
        {
            return;
        }

        if (raw.TargetId != Buffer.ActiveTargetId)
        {
            Publish(Buffer.SwitchTarget(raw.TargetId));
        }

        var modifiers = _modifiers.Current;

        if ((modifiers & (KeyboardModifiers.Control | KeyboardModifiers.Alt | KeyboardModifiers.Windows)) != KeyboardModifiers.None)
        {
            // A shortcut may replace or move text in ways we cannot observe.
            Publish(Buffer.Reset());
            return;
        }

        switch (raw.VirtualKey)
        {
            case VirtualKeys.Back:
                Publish(Buffer.Apply(new TextEditEvent(TextEditKind.Backspace, '\0')));
                return;

            case VirtualKeys.Delete:
                // Delete can remove a selection even when it ordinarily edits after the caret.
                Publish(Buffer.Reset());
                return;

            case VirtualKeys.Left:
            case VirtualKeys.Right:
            case VirtualKeys.Up:
            case VirtualKeys.Down:
            case VirtualKeys.Home:
            case VirtualKeys.End:
            case VirtualKeys.PageUp:
            case VirtualKeys.PageDown:
            case VirtualKeys.Tab:
            case VirtualKeys.Return:
            case VirtualKeys.Escape:
                Publish(Buffer.Reset());
                return;
        }

        if (IsSecureField(raw.TargetId))
        {
            if (!Buffer.Current.IsSecure)
            {
                Publish(Buffer.Apply(new TextEditEvent(TextEditKind.SecureField, '\0')));
            }

            return;
        }

        var character = _map.GetCharacter(raw.ScanCode, modifiers);
        if (character is null or '\0')
        {
            return;
        }

        Buffer.Current.ResumeAfterSecureField();
        TextBufferSnapshot snapshot = Buffer.Apply(new TextEditEvent(TextEditKind.Character, character.Value)
        {
            Keystroke = new TypedKeystroke(raw.ScanCode, modifiers),
        });
        Publish(snapshot);
        if (character == ' ' && raw.VirtualKey == VirtualKeys.Space)
        {
            SpaceTyped?.Invoke(this, raw);
            _spaceKeyDownHandled = raw.Handled;
        }
    }

    private void OnBoundaryDetected(object? sender, InputBoundaryEventArgs e)
    {
        _probe.Invalidate();
        Publish(Buffer.SwitchTarget(e.TargetId));
        if (e.FocusChanged)
        {
            _probe.Probe(e.TargetId);
        }
    }

    private bool IsSecureField(long targetId)
    {
        var security = _probe.Probe(targetId);

        if (security == FieldSecurity.Secure)
        {
            return true;
        }

        if (security == FieldSecurity.NotSecure)
        {
            return false;
        }

        return _options.TreatUnknownFieldsAsSecure;
    }

    private void Publish(TextBufferSnapshot snapshot)
    {
        if (snapshot.IsSecure)
        {
            return;
        }

        BufferChanged?.Invoke(this, snapshot);
    }
}
