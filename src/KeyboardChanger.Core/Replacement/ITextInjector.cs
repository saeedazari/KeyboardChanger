namespace KeyboardChanger.Core.Replacement;

/// <summary>
/// Writes text into the focused control. Implementations must use real key input
/// (SendInput with KEYEVENTF_UNICODE on Windows), never the clipboard, and must mark
/// the events as injected so the monitor ignores them.
/// </summary>
public interface ITextInjector
{
    /// <summary>Presses Backspace <paramref name="characterCount"/> times.</summary>
    void DeleteBackwards(int characterCount);

    /// <summary>Types <paramref name="text"/> as Unicode input.</summary>
    void TypeText(string text);

    /// <summary>Replaces the suffix before the caret.</summary>
    void ReplaceBackwards(int characterCount, string text)
    {
        DeleteBackwards(characterCount);
        TypeText(text);
    }

    /// <summary>Replaces the given text immediately before the caret.</summary>
    void ReplaceSuffix(string original, string replacement) => ReplaceBackwards(original.Length, replacement);
}
