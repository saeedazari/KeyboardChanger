using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// A concrete replacement of the tracked phrase: delete what was typed and type the converted
/// text in its place. The buffer identity and version make stale plans detectable.
/// </summary>
public sealed record CorrectionPlan(
    long TargetId,
    string ChannelId,
    long BufferVersion,
    string TypedText,
    string ReplacementText,
    CorrectionConfidence Confidence,
    string LayoutPairId)
{
    /// <summary>
    /// Identifier of the layout the text was typed in, used to restore the layout on undo.
    /// </summary>
    public string? SourceLayoutId { get; init; }

    /// <summary>
    /// Identifier of the layout the replacement text belongs to. After the correction the target
    /// window is switched to it, so the next keystroke continues in the corrected language.
    /// </summary>
    public string? TargetLayoutId { get; init; }

    /// <summary>How many characters have to be deleted before the replacement is typed.</summary>
    public int CharactersToDelete => TypedText.Length;

    /// <summary>Only a high-confidence plan may be applied without asking.</summary>
    public bool ShouldApply => Confidence == CorrectionConfidence.High;

    /// <summary>Medium confidence plans are offered, never applied.</summary>
    public bool ShouldSuggest => Confidence >= CorrectionConfidence.Medium;

    /// <summary>Builds a plan from the buffer snapshot the decision was computed for.</summary>
    public static CorrectionPlan? FromDecision(TextBufferSnapshot snapshot, CorrectionDecision decision)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(decision);

        if (snapshot.IsSecure || !snapshot.HasText || !decision.ShouldSuggest)
        {
            return null;
        }

        if (decision.Candidate is null || decision.SuggestedText is null)
        {
            return null;
        }

        return new CorrectionPlan(
            snapshot.TargetId,
            snapshot.ChannelId,
            snapshot.Version,
            snapshot.Text,
            decision.SuggestedText,
            decision.Confidence,
            decision.Candidate.LayoutPairId)
        {
            SourceLayoutId = decision.Candidate.SourceLayoutId,
            TargetLayoutId = decision.Candidate.TargetLayoutId,
        };
    }
}
