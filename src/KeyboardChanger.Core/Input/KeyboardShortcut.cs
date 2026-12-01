namespace KeyboardChanger.Core.Input;

/// <summary>A key plus the exact modifier set it must be pressed with.</summary>
public readonly record struct KeyboardShortcut(int VirtualKey, KeyboardModifiers Modifiers)
{
    /// <summary>The default undo shortcut: Ctrl+Alt+Z.</summary>
    public static KeyboardShortcut UndoDefault { get; } =
        new(0x5A, KeyboardModifiers.Control | KeyboardModifiers.Alt);

    /// <summary>
    /// True when the key and the modifiers match exactly. Caps Lock is ignored; any other extra
    /// modifier means the user pressed a different shortcut.
    /// </summary>
    public bool Matches(int virtualKey, KeyboardModifiers modifiers)
    {
        if (virtualKey != VirtualKey)
        {
            return false;
        }

        var actual = modifiers & ~KeyboardModifiers.CapsLock;
        var required = Modifiers & ~KeyboardModifiers.CapsLock;
        return actual == required;
    }

    public override string ToString() => $"{Modifiers}+0x{VirtualKey:X2}";
}
