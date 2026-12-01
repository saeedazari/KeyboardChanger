namespace KeyboardChanger.Core.Replacement;

/// <summary>Safety limits for an automatic replacement.</summary>
public sealed record ReplacementOptions
{
    public static ReplacementOptions Default { get; } = new();

    /// <summary>
    /// Refuse to backspace more characters than this, so a corrupt buffer can never wipe a whole
    /// document.
    /// </summary>
    public int MaximumCharactersToDelete { get; init; } = 512;

    public void Validate()
    {
        if (MaximumCharactersToDelete < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumCharactersToDelete),
                MaximumCharactersToDelete,
                "At least one character must be deletable.");
        }
    }
}
