namespace KeyboardChanger.Core.Input;

public sealed class TextBufferOptions
{
    /// <summary>How many characters are kept per channel. Older characters are dropped.</summary>
    public int MaxCharacters { get; init; } = 256;

    /// <summary>How many targets are tracked at once.</summary>
    public int MaxChannels { get; init; } = 4;

    /// <summary>
    /// When a field-probe cannot decide, treat the field as a password field and leave the text alone.
    /// This is the conservative default ("do not touch when unsure").
    /// </summary>
    public bool TreatUnknownFieldsAsSecure { get; init; } = true;

    public void Validate()
    {
        if (MaxCharacters < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxCharacters),
                MaxCharacters,
                "MaxCharacters must be at least 2.");
        }

        if (MaxChannels < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxChannels),
                MaxChannels,
                "MaxChannels must be at least 1.");
        }
    }
}
