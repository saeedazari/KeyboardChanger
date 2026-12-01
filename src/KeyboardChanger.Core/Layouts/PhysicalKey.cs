namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// A physical key on the main keyboard block, identified by its Set 1 scancode.
/// The scancode, not the character printed on the key, is what makes a mapping
/// a keyboard-layout mapping instead of a transliteration.
/// </summary>
/// <param name="Scancode">Set 1 scancode of the key (for example 0x1F for the <c>A</c> key).</param>
/// <param name="Shifted">Whether the key was pressed together with Shift.</param>
public readonly record struct PhysicalKey(byte Scancode, bool Shifted)
{
    public override string ToString() => Shifted ? $"0x{Scancode:X2}+Shift" : $"0x{Scancode:X2}";
}
