using System.Globalization;

namespace KeyboardChanger.Core.Input;

/// <summary>Routes text-editing events into the buffer of the active target and resets it conservatively.</summary>
public sealed class TextBufferManager
{
    private readonly TextBufferOptions _options;
    private readonly Dictionary<long, TextBufferChannel> _channels = new();
    private readonly List<long> _order = new();

    public TextBufferManager(TextBufferOptions? options = null)
    {
        _options = options ?? new TextBufferOptions();
        _options.Validate();

        Current = new TextBufferChannel(ChannelId(0), _options.MaxCharacters, 0);
        _channels[0] = Current;
        _order.Add(0);
    }

    public TextBufferChannel Current { get; private set; }

    public long ActiveTargetId { get; private set; }

    public IReadOnlyList<long> TrackedTargets => _order;

    public TextBufferSnapshot Apply(TextEditEvent edit)
    {
        switch (edit.Kind)
        {
            case TextEditKind.TargetChanged:
                return SwitchTarget(edit.TargetId);

            case TextEditKind.CaretMoved:
            case TextEditKind.PointerClicked:
                return Reset();

            case TextEditKind.Backspace:
                Current.Backspace();
                return Current.Snapshot();

            case TextEditKind.SecureField:
                Current.MarkSecure();
                return Current.Snapshot();

            case TextEditKind.Character:
                Current.Append(edit.Character, edit.Keystroke);
                return Current.Snapshot();

            default:
                return Current.Snapshot();
        }
    }

    /// <summary>Switches the active channel, starting from an empty buffer.</summary>
    public TextBufferSnapshot SwitchTarget(long targetId)
    {
        if (targetId == ActiveTargetId)
        {
            Current.Reset();
            return Current.Snapshot();
        }

        if (_channels.TryGetValue(targetId, out var channel))
        {
            channel.Reset();
        }
        else
        {
            channel = new TextBufferChannel(ChannelId(targetId), _options.MaxCharacters, targetId);
            _channels[targetId] = channel;
            _order.Add(targetId);
            Trim();
        }

        ActiveTargetId = targetId;
        Current = channel;
        return channel.Snapshot();
    }

    public TextBufferSnapshot Reset()
    {
        Current.Reset();
        return Current.Snapshot();
    }

    private static string ChannelId(long targetId) => "target:" + targetId.ToString(CultureInfo.InvariantCulture);

    private void Trim()
    {
        while (_order.Count > _options.MaxChannels)
        {
            var candidate = _order.Find(id => id != ActiveTargetId);
            _order.Remove(candidate);
            _channels.Remove(candidate);
        }
    }
}
