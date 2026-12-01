using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class TextBufferChannelTests
{
    [Fact]
    public void Append_builds_text_and_bumps_the_version()
    {
        var channel = new TextBufferChannel("t", 16);
        var before = channel.Version;

        channel.Append('a');
        channel.Append('b');

        Assert.Equal("ab", channel.Text);
        Assert.True(channel.Version > before);
    }

    [Fact]
    public void Capacity_drops_the_oldest_characters()
    {
        var channel = new TextBufferChannel("t", 3);

        channel.Append('a');
        channel.Append('b');
        channel.Append('c');
        channel.Append('d');

        Assert.Equal("bcd", channel.Text);
    }

    [Fact]
    public void Backspace_removes_the_last_character()
    {
        var channel = new TextBufferChannel("t", 16);
        channel.Append('a');
        channel.Append('b');

        Assert.True(channel.Backspace());
        Assert.Equal("a", channel.Text);
    }

    [Fact]
    public void Backspace_on_an_empty_buffer_is_a_no_op()
    {
        var channel = new TextBufferChannel("t", 16);

        Assert.False(channel.Backspace());
        Assert.Equal(string.Empty, channel.Text);
    }

    [Fact]
    public void Mark_secure_clears_the_text_and_blocks_appends()
    {
        var channel = new TextBufferChannel("t", 16);
        channel.Append('a');

        channel.MarkSecure();
        channel.Append('b');

        Assert.True(channel.IsSecure);
        Assert.Equal(string.Empty, channel.Text);
        Assert.False(channel.Backspace());
    }

    [Fact]
    public void Reset_unlocks_a_secure_channel()
    {
        var channel = new TextBufferChannel("t", 16);
        channel.MarkSecure();

        channel.Reset();
        channel.Append('x');

        Assert.False(channel.IsSecure);
        Assert.Equal("x", channel.Text);
    }

    [Fact]
    public void IsCurrent_rejects_a_stale_snapshot()
    {
        var channel = new TextBufferChannel("t", 16);
        channel.Append('a');
        var snapshot = channel.Snapshot();

        Assert.True(channel.IsCurrent(snapshot));

        channel.Append('b');

        Assert.False(channel.IsCurrent(snapshot));
    }
}
