using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Input;

/// <summary>
/// Reads characters straight from the Phase 1 layout tables: the scancode and the
/// shift state identify a <see cref="PhysicalKey"/>, and the layout says which
/// character that physical key produces.
/// </summary>
/// <remarks>
/// Caps Lock only changes the case of letters. Windows keeps Shift+8 as <c>*</c> and the
/// <c>-</c> key as <c>-</c> while Caps Lock is on, so the map must not invert those keys either;
/// inverting every key recorded <c>8</c> instead of <c>*</c> and made the correction delete
/// symbols the user typed.
/// </remarks>
public sealed class KeyboardLayoutScanCodeMap : IScanCodeCharacterMap
{
    private static readonly int ScanCodeCount = byte.MaxValue + 1;

    private readonly KeyboardLayout _layout;
    private readonly bool[] _casedKeys;

    public KeyboardLayoutScanCodeMap(KeyboardLayout layout)
    {
        _layout = layout ?? throw new ArgumentNullException(nameof(layout));
        _casedKeys = FindCasedKeys(layout);
    }

    public KeyboardLayout Layout => _layout;

    public char? GetCharacter(int scanCode, KeyboardModifiers modifiers)
    {
        if (scanCode is < byte.MinValue or > byte.MaxValue)
        {
            return null;
        }

        bool shiftHeld = (modifiers & KeyboardModifiers.Shift) != 0;
        bool capsOn = (modifiers & KeyboardModifiers.CapsLock) != 0;

        bool shifted = capsOn && _casedKeys[scanCode] ? !shiftHeld : shiftHeld;

        return _layout.TryGetCharacter(new PhysicalKey((byte)scanCode, shifted), out char character)
            ? character
            : null;
    }

    /// <summary>
    /// Marks the keys whose two shift states are the same letter in different case, which is the
    /// only case where Caps Lock means "the other shift state".
    /// </summary>
    private static bool[] FindCasedKeys(KeyboardLayout layout)
    {
        var cased = new bool[ScanCodeCount];

        foreach (KeyValuePair<PhysicalKey, char> pair in layout.KeyMap)
        {
            if (pair.Key.Shifted)
            {
                continue;
            }

            if (!layout.TryGetCharacter(new PhysicalKey(pair.Key.Scancode, true), out char shifted))
            {
                continue;
            }

            cased[pair.Key.Scancode] =
                shifted != pair.Value &&
                char.ToLowerInvariant(shifted) == char.ToLowerInvariant(pair.Value) &&
                char.IsLetter(pair.Value);
        }

        return cased;
    }
}
