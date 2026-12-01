namespace KeyboardChanger.Core.Replacement;

/// <summary>What happened to a correction plan.</summary>
public enum ReplacementOutcome
{
    /// <summary>The text was replaced and an undo entry was produced.</summary>
    Applied = 0,

    /// <summary>There was no plan, or it was only a suggestion.</summary>
    NotConfident,

    /// <summary>The foreground window changed between planning and applying.</summary>
    TargetChanged,

    /// <summary>The field turned out to be a password field.</summary>
    SecureField,

    /// <summary>The buffer moved on since the plan was computed.</summary>
    Stale,

    /// <summary>The plan exceeded the configured safety limits.</summary>
    Rejected,

    /// <summary>Injecting the keys failed.</summary>
    Failed,
}

/// <summary>The result of applying a plan, including the undo entry when it was applied.</summary>
public sealed record ReplacementResult(
    ReplacementOutcome Outcome,
    CorrectionPlan? Plan,
    UndoEntry? UndoEntry = null,
    string? Detail = null)
{
    public bool Applied => Outcome == ReplacementOutcome.Applied;
}
