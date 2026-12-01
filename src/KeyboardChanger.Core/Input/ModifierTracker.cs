namespace KeyboardChanger.Core.Input;

/// <summary>Tracks modifier state from raw key events, so the buffer does not depend on the OS keyboard state.</summary>
public sealed class ModifierTracker
{
    public KeyboardModifiers Current { get; private set; } = KeyboardModifiers.None;

    /// <summary>Applies a raw key event. Returns true when the key itself is a modifier key.</summary>
    public bool Apply(int virtualKey, bool isKeyDown)
    {
        switch (virtualKey)
        {
            case VirtualKeys.Shift:
            case VirtualKeys.LeftShift:
            case VirtualKeys.RightShift:
                Set(KeyboardModifiers.Shift, isKeyDown);
                return true;

            case VirtualKeys.Control:
            case VirtualKeys.LeftControl:
            case VirtualKeys.RightControl:
                Set(KeyboardModifiers.Control, isKeyDown);
                return true;

            case VirtualKeys.Menu:
            case VirtualKeys.LeftAlt:
            case VirtualKeys.RightAlt:
                Set(KeyboardModifiers.Alt, isKeyDown);
                return true;

            case VirtualKeys.LeftWindows:
            case VirtualKeys.RightWindows:
                Set(KeyboardModifiers.Windows, isKeyDown);
                return true;

            case VirtualKeys.Capital:
                if (isKeyDown)
                {
                    Toggle(KeyboardModifiers.CapsLock);
                }

                return true;

            default:
                return false;
        }
    }

    /// <summary>Replaces the tracked state, for example with the real keyboard state right after the hook is installed.</summary>
    public void Reset(KeyboardModifiers modifiers) => Current = modifiers;

    private void Set(KeyboardModifiers modifier, bool isKeyDown)
    {
        Current = isKeyDown ? Current | modifier : Current & ~modifier;
    }

    private void Toggle(KeyboardModifiers modifier) => Current ^= modifier;
}
