using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// Windows implementation of <see cref="IKeyboardEventSource"/>.
/// Start and Stop must be called on a thread that pumps messages (the WPF UI thread in Phase 5);
/// low-level hooks are delivered to the installing thread's message loop.
/// </summary>
public sealed class WindowsKeyboardEventSource : IKeyboardEventSource
{
    private readonly LowLevelKeyboardHook _keyboard = new();
    private readonly ForegroundAndClickWatcher _watcher = new();

    private bool _started;
    private bool _disposed;

    public WindowsKeyboardEventSource()
    {
        _keyboard.KeyEvent += (_, e) => KeyEvent?.Invoke(this, e);
        _watcher.BoundaryDetected += (_, e) => BoundaryDetected?.Invoke(this, e);
    }

    public event EventHandler<RawKeyboardEvent>? KeyEvent;

    public event EventHandler<InputBoundaryEventArgs>? BoundaryDetected;

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_started)
        {
            return;
        }

        _keyboard.Install();

        try
        {
            _watcher.Install();
        }
        catch
        {
            _watcher.Uninstall();
            _keyboard.Uninstall();
            throw;
        }

        _started = true;
    }

    public void Stop()
    {
        if (!_started)
        {
            return;
        }

        _watcher.Uninstall();
        _keyboard.Uninstall();
        _started = false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }
}
