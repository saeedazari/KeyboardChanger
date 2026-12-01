namespace KeyboardChanger.Core.Input;

/// <summary>Rolling text buffer for one target window.</summary>
public sealed class TextBufferChannel
{
    private readonly List<char> _characters = new();
    private readonly List<TypedKeystroke?> _keystrokes = new();
    private readonly int _capacity;
    private bool _hasDiscardedPrefix;

    public TextBufferChannel(string id, int capacity, long targetId = 0)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Channel id is required.", nameof(id));
        }

        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be positive.");
        }

        Id = id;
        TargetId = targetId;
        _capacity = capacity;
    }

    public string Id { get; }

    /// <summary>The window this channel belongs to, from the raw event target.</summary>
    public long TargetId { get; }

    public long Version { get; private set; }

    public bool IsSecure { get; private set; }

    public int Length => _characters.Count;

    public string Text => new(_characters.ToArray());

    public void Append(char character) => Append(character, null);

    internal void Append(char character, TypedKeystroke? keystroke)
    {
        if (IsSecure || character == '\0')
        {
            return;
        }

        _characters.Add(character);
        _keystrokes.Add(keystroke);

        if (_characters.Count > _capacity)
        {
            _characters.RemoveAt(0);
            _keystrokes.RemoveAt(0);
            _hasDiscardedPrefix = true;
        }

        Version++;
    }

    public bool Backspace()
    {
        if (IsSecure || _characters.Count == 0)
        {
            return false;
        }

        _characters.RemoveAt(_characters.Count - 1);
        _keystrokes.RemoveAt(_keystrokes.Count - 1);
        Version++;
        return true;
    }

    public void Reset()
    {
        _characters.Clear();
        _keystrokes.Clear();
        _hasDiscardedPrefix = false;
        IsSecure = false;
        Version++;
    }

    public void MarkSecure()
    {
        _characters.Clear();
        _keystrokes.Clear();
        _hasDiscardedPrefix = true;
        IsSecure = true;
        Version++;
    }

    internal void ResumeAfterSecureField() => IsSecure = false;

    public TextBufferSnapshot Snapshot() => new(Id, TargetId, Text, Version, IsSecure)
    {
        HasDiscardedPrefix = _hasDiscardedPrefix,
    };

    internal TextBufferSnapshot SnapshotWithKeystrokes() =>
        Snapshot() with { Keystrokes = _keystrokes.ToArray() };

    public bool IsCurrent(TextBufferSnapshot snapshot) =>
        snapshot.ChannelId == Id && snapshot.Version == Version && snapshot.IsSecure == IsSecure;
}
