using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class TextBufferManagerTests
{
    private static TextEditEvent Character(char c) => new(TextEditKind.Character, c);

    [Fact]
    public void Characters_accumulate()
    {
        var manager = new TextBufferManager();

        manager.Apply(Character('a'));
        manager.Apply(Character('b'));

        Assert.Equal("ab", manager.Current.Text);
    }

    [Fact]
    public void Caret_movement_clears_the_buffer()
    {
        var manager = new TextBufferManager();
        manager.Apply(Character('a'));

        var snapshot = manager.Apply(new TextEditEvent(TextEditKind.CaretMoved, '\0'));

        Assert.Equal(string.Empty, snapshot.Text);
        Assert.Equal(string.Empty, manager.Current.Text);
    }

    [Fact]
    public void Pointer_click_clears_the_buffer()
    {
        var manager = new TextBufferManager();
        manager.Apply(Character('a'));

        manager.Apply(new TextEditEvent(TextEditKind.PointerClicked, '\0'));

        Assert.Equal(string.Empty, manager.Current.Text);
    }

    [Fact]
    public void Backspace_removes_the_last_character()
    {
        var manager = new TextBufferManager();
        manager.Apply(Character('a'));
        manager.Apply(Character('b'));

        manager.Apply(new TextEditEvent(TextEditKind.Backspace, '\0'));

        Assert.Equal("a", manager.Current.Text);
    }

    [Fact]
    public void Secure_field_marks_the_channel()
    {
        var manager = new TextBufferManager();
        manager.Apply(Character('a'));

        var snapshot = manager.Apply(new TextEditEvent(TextEditKind.SecureField, '\0'));

        Assert.True(snapshot.IsSecure);
        Assert.Equal(string.Empty, snapshot.Text);
    }

    [Fact]
    public void Switching_target_starts_from_an_empty_buffer()
    {
        var manager = new TextBufferManager();
        manager.Apply(Character('a'));

        manager.SwitchTarget(99);

        Assert.Equal(99, manager.ActiveTargetId);
        Assert.Equal(string.Empty, manager.Current.Text);
    }

    [Fact]
    public void Returning_to_a_previous_target_starts_again_from_empty()
    {
        var manager = new TextBufferManager();
        manager.SwitchTarget(10);
        manager.Apply(Character('a'));
        manager.SwitchTarget(11);

        manager.SwitchTarget(10);

        Assert.Equal(string.Empty, manager.Current.Text);
    }

    [Fact]
    public void Tracked_targets_are_capped()
    {
        var manager = new TextBufferManager(new TextBufferOptions { MaxChannels = 2 });

        manager.SwitchTarget(1);
        manager.SwitchTarget(2);
        manager.SwitchTarget(3);

        Assert.True(manager.TrackedTargets.Count <= 2);
        Assert.Contains(manager.ActiveTargetId, manager.TrackedTargets);
    }

    [Fact]
    public void Invalid_options_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new TextBufferManager(new TextBufferOptions { MaxCharacters = 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new TextBufferManager(new TextBufferOptions { MaxChannels = 0 }));
    }
}
