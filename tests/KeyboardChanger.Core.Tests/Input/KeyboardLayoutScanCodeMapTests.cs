using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Tests.Input;

/// <summary>Verifies the wiring between the input pipeline and the Phase 1 layout tables.</summary>
public class KeyboardLayoutScanCodeMapTests
{
    private const int ScancodeA = 0x1E;
    private const int ScancodeS = 0x1F;

    [Fact]
    public void Us_layout_maps_a_scancode_to_its_character()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Equal('a', map.GetCharacter(ScancodeA, KeyboardModifiers.None));
    }

    [Fact]
    public void Shift_selects_the_shifted_entry()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Equal('A', map.GetCharacter(ScancodeA, KeyboardModifiers.Shift));
    }

    [Fact]
    public void Caps_lock_inverts_shift()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Equal('A', map.GetCharacter(ScancodeA, KeyboardModifiers.CapsLock));
        Assert.Equal('a', map.GetCharacter(ScancodeA, KeyboardModifiers.Shift | KeyboardModifiers.CapsLock));
    }

    [Fact]
    public void Persian_layout_maps_the_same_physical_key_to_a_persian_character()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.PersianStandard);

        Assert.Equal('س', map.GetCharacter(ScancodeS, KeyboardModifiers.None));
    }

    [Theory]
    [InlineData(0x0C, '-')]                 // the minus key stays -
    [InlineData(0x0D, '=')]                 // the equals key stays =
    [InlineData(0x34, '.')]                 // the period key stays .
    [InlineData(0x35, '/')]                 // the slash key stays /
    public void Caps_lock_never_turns_a_symbol_into_another_character(int scanCode, char expected)
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Equal(expected, map.GetCharacter(scanCode, KeyboardModifiers.CapsLock));
    }

    [Theory]
    [InlineData(KeyboardModifiers.Shift | KeyboardModifiers.CapsLock, '*')]
    [InlineData(KeyboardModifiers.Shift, '*')]
    [InlineData(KeyboardModifiers.CapsLock, '8')]
    public void Shift_and_caps_lock_combine_only_for_letters(KeyboardModifiers modifiers, char expected)
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Equal(expected, map.GetCharacter(0x09, modifiers));
    }

    [Fact]
    public void Caps_lock_leaves_persian_letters_alone()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.PersianStandard);

        Assert.Equal('س', map.GetCharacter(ScancodeS, KeyboardModifiers.CapsLock));
        Assert.Equal('ئ', map.GetCharacter(ScancodeS, KeyboardModifiers.Shift | KeyboardModifiers.CapsLock));
    }

    [Fact]
    public void Unmapped_scancodes_return_null()
    {
        var map = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);

        Assert.Null(map.GetCharacter(0xFA, KeyboardModifiers.None));
        Assert.Null(map.GetCharacter(-1, KeyboardModifiers.None));
        Assert.Null(map.GetCharacter(0x100, KeyboardModifiers.None));
    }

    [Fact]
    public void The_monitor_buffers_real_layout_characters()
    {
        var byLayout = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);
        var map = new DelegateScanCodeMap((scanCode, modifiers) => byLayout.GetCharacter(scanCode, modifiers));

        var source = new FakeKeyboardEventSource();
        var probe = new StubFieldSecurityProbe().Returns(FieldSecurity.NotSecure);
        using var monitor = new KeyboardMonitor(source, map, probe);
        monitor.Start();

        source.RaiseCharacter(ScancodeA);
        source.RaiseCharacter(ScancodeS);

        Assert.Equal("as", monitor.Buffer.Current.Text);
    }
}
