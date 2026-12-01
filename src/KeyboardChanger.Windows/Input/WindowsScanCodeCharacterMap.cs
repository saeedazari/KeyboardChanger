using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// Reads characters from the layout that is actually active in the foreground window, so the
/// buffer always holds what the user sees on screen. Only the layouts this application ships
/// (US English and the Persian layout for fa-IR) are recognised; any other input language
/// produces no character, which keeps the buffer empty instead of guessing.
/// </summary>
public sealed class WindowsScanCodeCharacterMap : IScanCodeCharacterMap
{
    private const int EnglishLanguageId = 0x0409;
    private const int PersianLanguageId = 0x0429;

    private readonly IScanCodeCharacterMap _english;
    private readonly IScanCodeCharacterMap _persianStandard;
    private readonly IScanCodeCharacterMap _persianLegacy;
    private readonly IScanCodeCharacterMap _fallback;
    private readonly bool? _preferLegacyPersian;
    private readonly Dictionary<IntPtr, char> _persianLayoutMarkers = new();

    public WindowsScanCodeCharacterMap(KeyboardLayout fallback, bool? preferLegacyPersian = null)
    {
        ArgumentNullException.ThrowIfNull(fallback);

        _english = new KeyboardLayoutScanCodeMap(KeyboardLayouts.UsEnglish);
        _persianStandard = new KeyboardLayoutScanCodeMap(KeyboardLayouts.PersianStandard);
        _persianLegacy = new KeyboardLayoutScanCodeMap(KeyboardLayouts.PersianLegacy);
        _fallback = new KeyboardLayoutScanCodeMap(fallback);
        _preferLegacyPersian = preferLegacyPersian;
    }

    public char? GetCharacter(int scanCode, KeyboardModifiers modifiers)
    {
        IScanCodeCharacterMap? map = ForActiveLayout();
        return map?.GetCharacter(scanCode, modifiers);
    }

    /// <summary>The map for the foreground thread's keyboard layout, or null when it is not shipped.</summary>
    public IScanCodeCharacterMap? ForActiveLayout()
    {
        IntPtr layout = ActiveLayout();
        if (layout == IntPtr.Zero)
        {
            return _fallback;
        }

        // The low word of the HKL is the input language id.
        return LanguageId(layout) switch
        {
            EnglishLanguageId => _english,
            PersianLanguageId => PersianMarker(layout) switch
            {
                'پ' => _persianStandard,
                'ئ' => _persianLegacy,
                _ => null,
            },
            _ => null,
        };
    }

    /// <summary>Selects the active Persian variant, or an installed variant for English to Persian.</summary>
    public bool UseLegacyPersian()
    {
        IntPtr active = ActiveLayout();
        if (LanguageId(active) == PersianLanguageId)
        {
            return PersianMarker(active) == 'ئ';
        }

        if (_preferLegacyPersian is bool preferred)
        {
            return preferred;
        }

        bool legacyInstalled = false;
        foreach (IntPtr layout in NativeMethods.InstalledKeyboardLayouts())
        {
            if (LanguageId(layout) != PersianLanguageId)
            {
                continue;
            }

            char marker = PersianMarker(layout);
            if (marker == 'پ')
            {
                return false;
            }

            legacyInstalled |= marker == 'ئ';
        }

        return legacyInstalled;
    }

    internal static int LanguageId(IntPtr layout) => (int)(layout.ToInt64() & 0xFFFF);

    internal static char ReadPersianMarker(IntPtr layout)
    {
        // The physical M key distinguishes the two Windows Persian tables.
        var text = new char[4];
        int count = NativeMethods.ToUnicodeEx(0x4D, 0x32, new byte[256], text, text.Length, 4, layout);
        return count == 1 ? text[0] : '\0';
    }

    private char PersianMarker(IntPtr layout)
    {
        if (!_persianLayoutMarkers.TryGetValue(layout, out char marker))
        {
            marker = ReadPersianMarker(layout);
            _persianLayoutMarkers[layout] = marker;
        }

        return marker;
    }

    private static IntPtr ActiveLayout()
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        uint threadId = window == IntPtr.Zero ? 0 : NativeMethods.GetWindowThreadProcessId(window, out _);
        return threadId == 0 ? IntPtr.Zero : NativeMethods.GetKeyboardLayout(threadId);
    }
}
