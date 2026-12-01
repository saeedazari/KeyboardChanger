namespace KeyboardChanger.Core.Input;

/// <summary>One low-level keyboard event, already normalised into plain data.</summary>
public sealed record RawKeyboardEvent(
    int VirtualKey,
    int ScanCode,
    bool IsKeyDown,
    bool IsInjected,
    long TargetId)
{
    public bool Handled { get; set; }
}

/// <summary>Something happened that invalidates the caret position: a foreground change or a mouse click.</summary>
public readonly record struct InputBoundaryEventArgs(long TargetId, bool FocusChanged = false);
