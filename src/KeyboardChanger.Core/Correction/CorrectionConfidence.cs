namespace KeyboardChanger.Core.Correction;

/// <summary>How sure the engine is that a converted text is the intended one.</summary>
public enum CorrectionConfidence
{
    /// <summary>Not convincing enough: leave the text alone.</summary>
    None = 0,

    /// <summary>Probably the intended text: show it as a suggestion, do not apply it.</summary>
    Medium = 1,

    /// <summary>Clearly the intended text: safe to replace automatically.</summary>
    High = 2,
}
