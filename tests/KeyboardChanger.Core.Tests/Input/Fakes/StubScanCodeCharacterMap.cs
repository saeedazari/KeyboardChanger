using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

internal sealed class StubScanCodeCharacterMap : IScanCodeCharacterMap
{
    private readonly Dictionary<int, char> _plain = new();
    private readonly Dictionary<int, char> _shifted = new();

    public List<(int ScanCode, KeyboardModifiers Modifiers)> Calls { get; } = new();

    public StubScanCodeCharacterMap Map(char character, int scanCode, bool shift = false)
    {
        if (shift)
        {
            _shifted[scanCode] = character;
        }
        else
        {
            _plain[scanCode] = character;
        }

        return this;
    }

    public char? GetCharacter(int scanCode, KeyboardModifiers modifiers)
    {
        Calls.Add((scanCode, modifiers));

        var shifted = (modifiers & KeyboardModifiers.Shift) != 0;
        var table = shifted ? _shifted : _plain;

        if (table.TryGetValue(scanCode, out var character))
        {
            return character;
        }

        return _plain.TryGetValue(scanCode, out var fallback) ? fallback : null;
    }
}
