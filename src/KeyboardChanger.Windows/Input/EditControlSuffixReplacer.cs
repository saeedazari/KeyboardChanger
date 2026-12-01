using System.Runtime.InteropServices;
using System.Text;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

// Backspace can remove a whole grapheme or only one code point, depending on the editor.
// A classic Edit control lets us verify and replace the exact UTF-16 range instead.
internal static class EditControlSuffixReplacer
{
    private const uint GetText = 0x000D;
    private const uint GetTextLength = 0x000E;
    private const uint GetSelection = 0x00B0;
    private const uint SetSelection = 0x00B1;
    private const uint ReplaceSelection = 0x00C2;
    private const uint AbortIfHung = 0x0002;
    private const uint TimeoutMs = 60;
    private const int WindowStyle = -16;
    private const int ReadOnlyStyle = 0x0800;
    private const int PasswordStyle = 0x0020;

    internal static void Replace(string original, string replacement)
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        IntPtr control = FocusOf(window);
        var className = new StringBuilder(32);
        if (control == IntPtr.Zero ||
            NativeMethods.GetClassName(control, className, className.Capacity) == 0 ||
            !className.ToString().Equals("Edit", StringComparison.OrdinalIgnoreCase) ||
            (NativeMethods.GetWindowLong(control, WindowStyle) & (ReadOnlyStyle | PasswordStyle)) != 0 ||
            !Send(control, NativeMethods.EmGetPasswordChar, 0, 0, out var password) ||
            password != 0)
        {
            throw new TextInjectionException("This field does not support exact replacement of combining characters.");
        }

        if (!Send(control, GetSelection, 0, 0, out nint selection) || selection == -1 ||
            (selection & 0xFFFF) != ((selection >> 16) & 0xFFFF) ||
            !Send(control, GetTextLength, 0, 0, out nint length) || length >= 0xFFFF)
        {
            throw new TextInjectionException("Could not verify the selection in the focused field.");
        }

        int caret = (int)(selection & 0xFFFF);
        int start = caret - original.Length;
        var text = new StringBuilder((int)length + 1);
        if (start < 0 || caret > length ||
            NativeMethods.SendMessageTimeout(control, GetText, (nint)text.Capacity, text,
                AbortIfHung, TimeoutMs, out nint copied) == 0 ||
            copied != length || text.Length != length ||
            !text.ToString().AsSpan(start, original.Length).SequenceEqual(original) ||
            FocusOf(window) != control ||
            !Send(control, GetSelection, 0, 0, out nint currentSelection) || currentSelection != selection)
        {
            throw new TextInjectionException("The text before the caret could not be verified.");
        }

        if (!Send(control, SetSelection, start, caret, out _) ||
            NativeMethods.SendMessageTimeout(control, ReplaceSelection, 1, replacement,
                AbortIfHung, TimeoutMs, out _) == 0)
        {
            Send(control, SetSelection, caret, caret, out _);
            throw new TextInjectionException("The focused field did not accept the verified replacement.");
        }
    }

    private static IntPtr FocusOf(IntPtr window)
    {
        if (window == IntPtr.Zero || window != NativeMethods.GetForegroundWindow())
        {
            return IntPtr.Zero;
        }

        uint thread = NativeMethods.GetWindowThreadProcessId(window, out _);
        var info = new NativeMethods.GuiThreadInfo { Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>() };
        return thread != 0 && NativeMethods.GetGUIThreadInfo(thread, ref info) ? info.HwndFocus : IntPtr.Zero;
    }

    private static bool Send(IntPtr control, uint message, nint wParam, nint lParam, out nint result) =>
        NativeMethods.SendMessageTimeout(control, message, wParam, lParam, AbortIfHung, TimeoutMs, out result) != 0;
}
