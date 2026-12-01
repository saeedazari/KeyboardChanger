using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class ModifierTrackerTests
{
    [Theory]
    [InlineData(VirtualKeys.Shift)]
    [InlineData(VirtualKeys.LeftShift)]
    [InlineData(VirtualKeys.RightShift)]
    public void Both_shift_keys_set_the_shift_flag(int virtualKey)
    {
        var tracker = new ModifierTracker();

        Assert.True(tracker.Apply(virtualKey, true));
        Assert.Equal(KeyboardModifiers.Shift, tracker.Current);
    }

    [Fact]
    public void Key_up_clears_the_modifier()
    {
        var tracker = new ModifierTracker();
        tracker.Apply(VirtualKeys.LeftControl, true);
        tracker.Apply(VirtualKeys.LeftControl, false);

        Assert.Equal(KeyboardModifiers.None, tracker.Current);
    }

    [Fact]
    public void Modifiers_combine()
    {
        var tracker = new ModifierTracker();
        tracker.Apply(VirtualKeys.LeftControl, true);
        tracker.Apply(VirtualKeys.LeftAlt, true);

        Assert.Equal(KeyboardModifiers.Control | KeyboardModifiers.Alt, tracker.Current);
    }

    [Fact]
    public void Caps_lock_toggles_on_key_down_only()
    {
        var tracker = new ModifierTracker();

        tracker.Apply(VirtualKeys.Capital, true);
        Assert.Equal(KeyboardModifiers.CapsLock, tracker.Current);

        tracker.Apply(VirtualKeys.Capital, false);
        Assert.Equal(KeyboardModifiers.CapsLock, tracker.Current);

        tracker.Apply(VirtualKeys.Capital, true);
        Assert.Equal(KeyboardModifiers.None, tracker.Current);
    }

    [Fact]
    public void Non_modifier_keys_are_not_modifiers()
    {
        var tracker = new ModifierTracker();

        Assert.False(tracker.Apply(0x41, true));
        Assert.Equal(KeyboardModifiers.None, tracker.Current);
    }

    [Fact]
    public void Reset_seeds_the_state()
    {
        var tracker = new ModifierTracker();
        tracker.Reset(KeyboardModifiers.CapsLock);

        Assert.Equal(KeyboardModifiers.CapsLock, tracker.Current);
    }
}
