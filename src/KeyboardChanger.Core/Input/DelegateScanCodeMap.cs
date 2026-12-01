namespace KeyboardChanger.Core.Input;

/// <summary>Adapter that lets the app plug any layout lookup in without the hook knowing about it.</summary>
public sealed class DelegateScanCodeMap : IScanCodeCharacterMap
{
    private readonly Func<int, KeyboardModifiers, char?> _map;

    public DelegateScanCodeMap(Func<int, KeyboardModifiers, char?> map)
    {
        _map = map ?? throw new ArgumentNullException(nameof(map));
    }

    public char? GetCharacter(int scanCode, KeyboardModifiers modifiers) => _map(scanCode, modifiers);
}
