using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>Narrow fallback for Notepad++ document controls that do not report IsPassword.</summary>
internal static class NotepadPlusPlusEditor
{
    private const uint GetByteAt = 2007;
    private const uint GetCaret = 2008;
    private const uint GetAnchor = 2009;
    private const uint GetCodePage = 2137;
    private const uint GetReadOnly = 2140;
    private const uint SetSelection = 2160;
    private const uint GetSelectionMode = 2423;
    private const uint GetSelections = 2570;
    private const uint AbortIfHung = 0x0002;
    private const int TimeoutMs = 75;

    internal static bool IsDocumentEditor(IntPtr window, IntPtr control)
    {
        if (window == IntPtr.Zero || window != NativeMethods.GetForegroundWindow() ||
            control == IntPtr.Zero || !NativeMethods.IsChild(window, control) ||
            !HasClass(window, "Notepad++") || !HasClass(control, "Scintilla"))
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(window, out uint windowProcess);
        NativeMethods.GetWindowThreadProcessId(control, out uint controlProcess);
        return windowProcess != 0 && windowProcess == controlProcess;
    }

    internal static bool TryReplaceSuffix(string original, string replacement, Action<string> typeText)
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        IntPtr control = GetFocusedControl(window);
        if (!IsDocumentEditor(window, control))
        {
            return false;
        }

        // Scintilla positions are byte offsets. Verify the exact suffix using numeric
        // messages only, then select that UTF-8 range before sending Unicode input.
        var timer = Stopwatch.StartNew();
        nint Read(uint message, nint value = 0) => Send(control, message, value, 0, timer);
        nint caret = Read(GetCaret);
        byte[] expected = Encoding.UTF8.GetBytes(original);
        nint start = caret - expected.Length;

        if (start < 0 || Read(GetAnchor) != caret || Read(GetSelections) != 1 ||
            Read(GetSelectionMode) != 0 || Read(GetReadOnly) != 0 || Read(GetCodePage) != 65001)
        {
            throw new TextInjectionException("The Notepad++ selection or encoding cannot be safely replaced.");
        }

        for (int i = 0; i < expected.Length; i++)
        {
            if ((byte)Read(GetByteAt, start + i) != expected[i])
            {
                throw new TextInjectionException("The text before the Notepad++ caret has changed.");
            }
        }

        if (GetFocusedControl(window) != control || Read(GetCaret) != caret || Read(GetAnchor) != caret ||
            Read(GetSelections) != 1 || Read(GetSelectionMode) != 0)
        {
            throw new TextInjectionException("The Notepad++ caret or selection has changed.");
        }

        Send(control, SetSelection, start, caret, timer);
        try
        {
            if (GetFocusedControl(window) != control)
            {
                throw new TextInjectionException("The Notepad++ editor lost focus during the replacement.");
            }

            typeText(replacement);
        }
        catch (TextInjectionException)
        {
            NativeMethods.SendMessageTimeout(control, SetSelection, caret, caret, AbortIfHung, TimeoutMs, out _);
            throw;
        }

        return true;
    }

    private static nint Send(IntPtr control, uint message, nint first, nint second, Stopwatch timer)
    {
        long remaining = TimeoutMs - timer.ElapsedMilliseconds;
        if (remaining <= 0 ||
            NativeMethods.SendMessageTimeout(control, message, first, second,
                AbortIfHung, (uint)remaining, out nint result) == 0)
        {
            throw new TextInjectionException("The Notepad++ editor did not respond in time.");
        }

        return result;
    }

    private static IntPtr GetFocusedControl(IntPtr window)
    {
        if (window == IntPtr.Zero || window != NativeMethods.GetForegroundWindow())
        {
            return IntPtr.Zero;
        }

        uint thread = NativeMethods.GetWindowThreadProcessId(window, out _);
        var info = new NativeMethods.GuiThreadInfo { Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>() };
        return thread != 0 && NativeMethods.GetGUIThreadInfo(thread, ref info) ? info.HwndFocus : IntPtr.Zero;
    }

    private static bool HasClass(IntPtr window, string expected)
    {
        var name = new StringBuilder(expected.Length + 2);
        return NativeMethods.GetClassName(window, name, name.Capacity) != 0 &&
            name.ToString().Equals(expected, StringComparison.Ordinal);
    }
}
