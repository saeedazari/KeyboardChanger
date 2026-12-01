namespace KeyboardChanger.Core.Input;

/// <summary>Modifier keys held while a key was pressed, plus the toggled Caps Lock state.</summary>
[Flags]
public enum KeyboardModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
    Windows = 8,
    CapsLock = 16,
}
