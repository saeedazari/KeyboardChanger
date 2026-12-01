namespace KeyboardChanger.Core.Input;

/// <summary>Maps a physical key (scancode) to the character the active layout produces for it.</summary>
public interface IScanCodeCharacterMap
{
    char? GetCharacter(int scanCode, KeyboardModifiers modifiers);
}
