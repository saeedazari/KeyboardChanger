namespace KeyboardChanger.Core.Replacement;

/// <summary>Everything needed to put the typed text back after a replacement.</summary>
public sealed record UndoEntry(
    long TargetId,
    string ChannelId,
    string OriginalText,
    string ReplacementText,
    long BufferVersionAfterReplacement,
    string? SourceLayoutId = null);

/// <summary>What happened to an undo request.</summary>
public enum UndoOutcome
{
    Undone = 0,

    /// <summary>No replacement is waiting to be undone.</summary>
    NothingToUndo,

    /// <summary>The foreground window changed, so the undo target is no longer certain.</summary>
    TargetChanged,

    /// <summary>Text was typed after the replacement, so backspacing would delete the wrong text.</summary>
    BufferMoved,

    /// <summary>Injecting the keys failed.</summary>
    Failed,
}

/// <summary>The result of an undo request.</summary>
public sealed record UndoResult(UndoOutcome Outcome, UndoEntry? Entry = null, string? Detail = null)
{
    public bool Succeeded => Outcome == UndoOutcome.Undone;
}
