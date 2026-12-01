namespace KeyboardChanger.Core.Input;

/// <summary>Immutable view of a channel. The version makes stale analyses detectable.</summary>
public sealed record TextBufferSnapshot(
    string ChannelId,
    long TargetId,
    string Text,
    long Version,
    bool IsSecure)
{
    public bool HasDiscardedPrefix { get; init; }

    internal ReadOnlyMemory<TypedKeystroke?> Keystrokes { get; init; }

    public bool HasText => Text.Length > 0;

    internal TextBufferSnapshot Slice(int start, int length) => this with
    {
        Text = Text.Substring(start, length),
        Keystrokes = Keystrokes.IsEmpty ? Keystrokes : Keystrokes.Slice(start, length),
    };
}
