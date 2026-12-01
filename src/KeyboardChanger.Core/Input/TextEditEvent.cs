namespace KeyboardChanger.Core.Input;

public enum TextEditKind
{
    Character,
    Backspace,
    CaretMoved,
    PointerClicked,
    TargetChanged,
    SecureField,
}

/// <summary>A normalised text-editing event for the buffer.</summary>
public readonly record struct TextEditEvent(TextEditKind Kind, char Character, long TargetId = 0)
{
    internal TypedKeystroke? Keystroke { get; init; }
}

internal readonly record struct TypedKeystroke(int ScanCode, KeyboardModifiers Modifiers);
