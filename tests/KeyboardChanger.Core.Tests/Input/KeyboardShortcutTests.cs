using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class KeyboardShortcutTests
{
    private const int Z = 0x5A;

    [Fact]
    public void The_default_undo_hotkey_is_ctrl_alt_z()
    {
        KeyboardShortcut shortcut = KeyboardShortcut.UndoDefault;

        Assert.Equal(Z, shortcut.VirtualKey);
        Assert.Equal(KeyboardModifiers.Control | KeyboardModifiers.Alt, shortcut.Modifiers);
        Assert.True(shortcut.Matches(Z, KeyboardModifiers.Control | KeyboardModifiers.Alt));
    }

    [Fact]
    public void Caps_lock_does_not_break_the_match()
    {
        Assert.True(KeyboardShortcut.UndoDefault.Matches(
            Z,
            KeyboardModifiers.Control | KeyboardModifiers.Alt | KeyboardModifiers.CapsLock));
    }

    [Theory]
    [InlineData(KeyboardModifiers.Control)]
    [InlineData(KeyboardModifiers.Alt)]
    [InlineData(KeyboardModifiers.None)]
    [InlineData(KeyboardModifiers.Control | KeyboardModifiers.Alt | KeyboardModifiers.Shift)]
    [InlineData(KeyboardModifiers.Control | KeyboardModifiers.Alt | KeyboardModifiers.Windows)]
    public void A_different_modifier_set_does_not_match(KeyboardModifiers modifiers)
    {
        Assert.False(KeyboardShortcut.UndoDefault.Matches(Z, modifiers));
    }

    [Fact]
    public void A_different_key_does_not_match()
    {
        Assert.False(KeyboardShortcut.UndoDefault.Matches(0x59, KeyboardModifiers.Control | KeyboardModifiers.Alt));
    }

    [Fact]
    public void A_shortcut_can_be_configured()
    {
        var shortcut = new KeyboardShortcut(0x59, KeyboardModifiers.Control);

        Assert.True(shortcut.Matches(0x59, KeyboardModifiers.Control));
        Assert.False(shortcut.Matches(Z, KeyboardModifiers.Control));
    }
}
