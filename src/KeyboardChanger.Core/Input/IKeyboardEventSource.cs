namespace KeyboardChanger.Core.Input;

/// <summary>Source of raw input events. The Windows implementation wraps the low-level hooks.</summary>
public interface IKeyboardEventSource : IDisposable
{
    event EventHandler<RawKeyboardEvent>? KeyEvent;

    event EventHandler<InputBoundaryEventArgs>? BoundaryDetected;

    void Start();

    void Stop();
}
