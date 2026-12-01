using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

internal sealed class FakeKeyboardEventSource : IKeyboardEventSource
{
    public event EventHandler<RawKeyboardEvent>? KeyEvent;

    public event EventHandler<InputBoundaryEventArgs>? BoundaryDetected;

    public bool IsStarted { get; private set; }

    public int StartCount { get; private set; }

    public void Start()
    {
        StartCount++;
        IsStarted = true;
    }

    public void Stop() => IsStarted = false;

    public void Dispose() => IsStarted = false;

    public RawKeyboardEvent RaiseKey(
        int virtualKey,
        int scanCode,
        bool isKeyDown = true,
        bool isInjected = false,
        long targetId = 7)
    {
        var raw = new RawKeyboardEvent(virtualKey, scanCode, isKeyDown, isInjected, targetId);
        KeyEvent?.Invoke(this, raw);
        return raw;
    }

    public void RaiseCharacter(int scanCode, long targetId = 7) => RaiseKey(0, scanCode, targetId: targetId);

    public void RaiseBoundary(long targetId) =>
        BoundaryDetected?.Invoke(this, new InputBoundaryEventArgs(targetId));
}
