namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// Changes the input language of the window a correction was applied to, so the next keystroke is
/// typed in the language the corrected text is written in instead of the layout that produced the
/// wrong text.
/// </summary>
/// <remarks>
/// Implementations must change only the target window's layout, never a global setting, must not
/// type anything and must leave the layout alone when they cannot be sure about the request.
/// </remarks>
public interface IInputLanguageSwitcher
{
    /// <summary>
    /// Asks <paramref name="targetId"/> to use the layout with <paramref name="layoutId"/>, a
    /// keyboard layout identifier such as <c>00050429</c>.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the request was accepted; <see langword="false"/> when the id is
    /// unknown, the layout is not installed or the window refused the change.
    /// </returns>
    bool TrySwitchTo(string layoutId, long targetId);
}
