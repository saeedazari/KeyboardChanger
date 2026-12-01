using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Correction;

/// <summary>
/// A text produced by converting the typed text through a physical keyboard
/// layout pair, together with the language that layout pair is expected to
/// produce.
/// </summary>
/// <param name="ConvertedText">The text after the physical key mapping.</param>
/// <param name="TargetLanguage">The language <paramref name="ConvertedText"/> claims to be in.</param>
/// <param name="LayoutPairId">Identifier of the layout pair, for diagnostics and the UI.</param>
public sealed record CorrectionCandidate(
    string ConvertedText,
    Language TargetLanguage,
    string LayoutPairId)
{
    /// <summary>Identifier of the layout the text was typed in, when the candidate came from one.</summary>
    public string? SourceLayoutId { get; init; }

    /// <summary>Identifier of the layout <see cref="ConvertedText"/> belongs to, when known.</summary>
    public string? TargetLayoutId { get; init; }

    /// <summary>Creates a candidate and names the layout pair as <c>fromId-&gt;toId</c>.</summary>
    public static CorrectionCandidate FromLayouts(
        string convertedText,
        Language targetLanguage,
        KeyboardLayout from,
        KeyboardLayout to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        return new CorrectionCandidate(convertedText, targetLanguage, $"{from.Id}->{to.Id}")
        {
            SourceLayoutId = from.Id,
            TargetLayoutId = to.Id,
        };
    }
}
