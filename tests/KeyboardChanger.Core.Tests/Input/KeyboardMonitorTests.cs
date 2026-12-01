using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class KeyboardMonitorTests
{
    private static (KeyboardMonitor Monitor, FakeKeyboardEventSource Source, StubScanCodeCharacterMap Map, StubFieldSecurityProbe Probe) Create(
        TextBufferOptions? options = null,
        FieldSecurity security = FieldSecurity.NotSecure)
    {
        var source = new FakeKeyboardEventSource();
        var map = new StubScanCodeCharacterMap();
        var probe = new StubFieldSecurityProbe().Returns(security);
        var monitor = new KeyboardMonitor(source, map, probe, options);
        monitor.Start();

        return (monitor, source, map, probe);
    }

    [Fact]
    public void Typing_appends_characters_in_order()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31).Map('a', 30);

        source.RaiseCharacter(31);
        source.RaiseCharacter(30);

        Assert.Equal("sa", monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Injected_keys_are_ignored()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31);

        source.RaiseKey(0, 31, isInjected: true);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
        Assert.Empty(map.Calls);
    }

    [Fact]
    public void Key_up_events_do_not_append()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31);

        source.RaiseKey(0, 31, isKeyDown: false);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Backspace_removes_the_last_character()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31).Map('a', 30);
        source.RaiseCharacter(31);
        source.RaiseCharacter(30);

        source.RaiseKey(VirtualKeys.Back, 14);

        Assert.Equal("s", monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Forward_delete_invalidates_the_buffer_because_it_can_delete_a_selection()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31);
        source.RaiseCharacter(31);

        source.RaiseKey(VirtualKeys.Delete, 83);

        Assert.Empty(monitor.Buffer.Current.Text);
    }

    [Theory]
    [InlineData(VirtualKeys.Left)]
    [InlineData(VirtualKeys.Right)]
    [InlineData(VirtualKeys.Home)]
    [InlineData(VirtualKeys.End)]
    [InlineData(VirtualKeys.PageUp)]
    [InlineData(VirtualKeys.PageDown)]
    [InlineData(VirtualKeys.Return)]
    [InlineData(VirtualKeys.Tab)]
    [InlineData(VirtualKeys.Escape)]
    public void Caret_and_boundary_keys_clear_the_buffer(int virtualKey)
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31);
        source.RaiseCharacter(31);

        source.RaiseKey(virtualKey, 1);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Control_shortcuts_clear_the_buffer_and_are_not_buffered()
    {
        var (monitor, source, map, _) = Create();
        map.Map('s', 31).Map('v', 47);
        source.RaiseCharacter(31);

        source.RaiseKey(VirtualKeys.LeftControl, 29);
        source.RaiseKey(0, 47);
        source.RaiseKey(VirtualKeys.LeftControl, 29, isKeyDown: false);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Shift_state_reaches_the_scan_code_map()
    {
        var (monitor, source, map, _) = Create();
        map.Map('A', 30, shift: true);

        source.RaiseKey(VirtualKeys.LeftShift, 42);
        source.RaiseCharacter(30);

        Assert.Equal("A", monitor.Buffer.Current.Text);
        Assert.Equal(KeyboardModifiers.Shift, map.Calls[^1].Modifiers);
    }

    [Fact]
    public void A_secure_field_clears_the_buffer_and_is_not_published()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31).Map('a', 30);

        // Establish the target first, then the field turns out to be a password box.
        source.RaiseCharacter(31);

        var published = new List<TextBufferSnapshot>();
        monitor.BufferChanged += (_, snapshot) => published.Add(snapshot);

        probe.Returns(FieldSecurity.Secure);
        source.RaiseCharacter(30);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
        Assert.True(monitor.Buffer.Current.IsSecure);
        Assert.Empty(published);
    }

    [Fact]
    public void An_unknown_field_is_treated_as_secure_by_default()
    {
        var (monitor, source, map, _) = Create(security: FieldSecurity.Unknown);
        map.Map('s', 31);

        source.RaiseCharacter(31);

        Assert.True(monitor.Buffer.Current.IsSecure);
        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }

    [Fact]
    public void An_unknown_field_is_accepted_when_the_option_is_disabled()
    {
        var (monitor, source, map, _) = Create(
            new TextBufferOptions { TreatUnknownFieldsAsSecure = false },
            FieldSecurity.Unknown);
        map.Map('s', 31);

        source.RaiseCharacter(31);

        Assert.False(monitor.Buffer.Current.IsSecure);
        Assert.Equal("s", monitor.Buffer.Current.Text);
    }

    [Fact]
    public void A_known_safe_field_buffers_text()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31);
        probe.Returns(FieldSecurity.NotSecure);

        source.RaiseCharacter(31);

        Assert.Equal("s", monitor.Buffer.Current.Text);
    }

    [Fact]
    public void A_boundary_event_clears_the_buffer()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31);
        probe.Returns(FieldSecurity.NotSecure);
        source.RaiseCharacter(31);

        source.RaiseBoundary(7);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }

    [Fact]
    public void Switching_the_foreground_window_starts_a_new_buffer()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31);
        probe.Returns(FieldSecurity.NotSecure);
        source.RaiseCharacter(31);

        probe.Returns(FieldSecurity.NotSecure, 8);
        source.RaiseCharacter(31, targetId: 8);

        Assert.Equal(8, monitor.Buffer.ActiveTargetId);
        Assert.Equal(1, monitor.Buffer.Current.Text.Length);
    }

    [Fact]
    public void Buffered_text_is_published()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31);
        probe.Returns(FieldSecurity.NotSecure);
        var published = new List<TextBufferSnapshot>();
        monitor.BufferChanged += (_, snapshot) => published.Add(snapshot);

        source.RaiseCharacter(31);

        // Switching to the target publishes an empty reset snapshot first.
        Assert.Equal(2, published.Count);
        Assert.Equal(string.Empty, published[0].Text);
        Assert.Equal("s", published[^1].Text);
    }

    [Fact]
    public void A_snapshot_is_stale_after_more_typing()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31).Map('a', 30);
        probe.Returns(FieldSecurity.NotSecure);

        source.RaiseCharacter(31);
        var snapshot = monitor.Buffer.Current.Snapshot();
        source.RaiseCharacter(30);

        Assert.False(monitor.Buffer.Current.IsCurrent(snapshot));
    }

    [Fact]
    public void Stop_detaches_from_the_source()
    {
        var (monitor, source, map, probe) = Create();
        map.Map('s', 31);
        probe.Returns(FieldSecurity.NotSecure);

        monitor.Stop();
        source.RaiseCharacter(31);

        Assert.Equal(string.Empty, monitor.Buffer.Current.Text);
    }
}
