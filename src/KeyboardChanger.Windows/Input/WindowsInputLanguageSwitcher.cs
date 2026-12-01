using System.Globalization;
using System.Runtime.InteropServices;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// Switches the input language of one window by loading the requested layout and posting
/// <c>WM_INPUTLANGCHANGEREQUEST</c> to its focused control. Only the target window follows the
/// correction; the system default and every other application keep their layout.
/// </summary>
/// <remarks>
/// If the exact layout variant is not installed, any installed layout for the same input language
/// is used, because the wrong variant of the right language still types the right language. When
/// neither exists the switch is refused and the caller keeps the current layout.
/// </remarks>
public sealed class WindowsInputLanguageSwitcher : IInputLanguageSwitcher
{
    private const int LayoutIdLength = 8;

    public bool TrySwitchTo(string layoutId, long targetId)
    {
        if (!TryParseLayoutId(layoutId, out uint languageId))
        {
            return false;
        }

        var window = (IntPtr)targetId;
        if (window == IntPtr.Zero || window != NativeMethods.GetForegroundWindow())
        {
            return false;
        }

        IntPtr handle = LoadLayout(layoutId, languageId);
        if (handle == IntPtr.Zero || window != NativeMethods.GetForegroundWindow())
        {
            return false;
        }

        IntPtr focus = FocusOf(window);
        IntPtr recipient = focus != IntPtr.Zero ? focus : window;

        return NativeMethods.PostMessage(
            recipient,
            NativeMethods.WmInputLangChangeRequest,
            IntPtr.Zero,
            handle);
    }

    /// <summary>The scancode level of a KLID: eight hex digits whose low word is the language id.</summary>
    private static bool TryParseLayoutId(string? layoutId, out uint languageId)
    {
        languageId = 0;

        if (layoutId is null || layoutId.Length != LayoutIdLength)
        {
            return false;
        }

        if (!uint.TryParse(layoutId, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint klid))
        {
            return false;
        }

        languageId = klid & 0xFFFF;
        return true;
    }

    private static IntPtr LoadLayout(string layoutId, uint languageId)
    {
        IntPtr sameLanguage = IntPtr.Zero;
        foreach (IntPtr installed in NativeMethods.InstalledKeyboardLayouts())
        {
            if (WindowsScanCodeCharacterMap.LanguageId(installed) != languageId)
            {
                continue;
            }

            sameLanguage = installed;
            bool matches = layoutId switch
            {
                "00050429" => WindowsScanCodeCharacterMap.ReadPersianMarker(installed) == 'پ',
                "00000429" => WindowsScanCodeCharacterMap.ReadPersianMarker(installed) == 'ئ',
                "00000409" => (uint)installed.ToInt64() == 0x04090409,
                _ => false,
            };
            if (matches)
            {
                return installed;
            }
        }

        IntPtr exact = NativeMethods.LoadKeyboardLayout(layoutId, 0);
        return exact != IntPtr.Zero ? exact : sameLanguage;
    }

    /// <summary>The control that has keyboard focus on the target window's thread.</summary>
    private static IntPtr FocusOf(IntPtr window)
    {
        uint threadId = NativeMethods.GetWindowThreadProcessId(window, out _);
        if (threadId == 0)
        {
            return IntPtr.Zero;
        }

        var info = new NativeMethods.GuiThreadInfo { Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>() };

        return NativeMethods.GetGUIThreadInfo(threadId, ref info) ? info.HwndFocus : IntPtr.Zero;
    }
}
