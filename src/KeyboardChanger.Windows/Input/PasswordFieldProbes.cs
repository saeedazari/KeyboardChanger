using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>Runs the probes in order and stops at the first one that is not <see cref="FieldSecurity.Unknown"/>.</summary>
public sealed class CompositeFieldProbe : IFieldSecurityProbe
{
    private readonly IReadOnlyList<IFieldSecurityProbe> _probes;

    public CompositeFieldProbe(params IFieldSecurityProbe[] probes)
    {
        if (probes is null || probes.Length == 0)
        {
            throw new ArgumentException("At least one probe is required.", nameof(probes));
        }

        _probes = probes;
    }

    public FieldSecurity Probe(long targetId)
    {
        foreach (var probe in _probes)
        {
            var result = probe.Probe(targetId);
            if (result != FieldSecurity.Unknown)
            {
                return result;
            }
        }

        return FieldSecurity.Unknown;
    }
}

/// <summary>
/// Falls back to classic Win32 edit controls and the known Notepad++ document editor.
/// </summary>
public sealed class EditControlPasswordProbe : IFieldSecurityProbe
{
    private const string EditClassPrefix = "Edit";

    public FieldSecurity Probe(long targetId)
    {
        var window = (IntPtr)targetId;

        if (window == IntPtr.Zero || !NativeMethods.IsWindowVisible(window))
        {
            return FieldSecurity.Unknown;
        }

        var threadId = NativeMethods.GetWindowThreadProcessId(window, out _);
        if (threadId == 0)
        {
            return FieldSecurity.Unknown;
        }

        var info = new NativeMethods.GuiThreadInfo
        {
            Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>(),
        };

        if (!NativeMethods.GetGUIThreadInfo(threadId, ref info) || info.HwndFocus == IntPtr.Zero)
        {
            return FieldSecurity.Unknown;
        }

        if (NotepadPlusPlusEditor.IsDocumentEditor(window, info.HwndFocus))
        {
            return FieldSecurity.NotSecure;
        }

        var className = new StringBuilder(64);
        if (NativeMethods.GetClassName(info.HwndFocus, className, className.Capacity) == 0)
        {
            return FieldSecurity.Unknown;
        }

        if (!className.ToString().StartsWith(EditClassPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return FieldSecurity.Unknown;
        }

        var passwordChar = NativeMethods.SendMessage(
            info.HwndFocus,
            NativeMethods.EmGetPasswordChar,
            IntPtr.Zero,
            IntPtr.Zero);

        return passwordChar == IntPtr.Zero ? FieldSecurity.NotSecure : FieldSecurity.Secure;
    }
}

/// <summary>
/// UI Automation's IsPassword property, which covers modern controls (browsers, Electron, WinUI).
/// UIA calls cross process boundaries and can block, so callers must not run this on a hot path
/// that also serves the keyboard hook; Phase 5 dispatches it off the hook thread.
/// </summary>
public sealed class UiaPasswordProbe : IFieldSecurityProbe
{
    public FieldSecurity Probe(long targetId)
    {
        var window = (IntPtr)targetId;

        if (window == IntPtr.Zero)
        {
            return FieldSecurity.Unknown;
        }

        try
        {
            var focused = AutomationElement.FocusedElement;
            if (focused is null)
            {
                return FieldSecurity.Unknown;
            }

            var owner = AutomationElement.FromHandle(window);
            if (owner is not null && !IsWithin(focused, owner))
            {
                return FieldSecurity.Unknown;
            }

            var value = focused.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty, ignoreDefaultValue: true);

            return value is bool isPassword
                ? isPassword ? FieldSecurity.Secure : FieldSecurity.NotSecure
                : FieldSecurity.Unknown;
        }
        catch (ElementNotAvailableException)
        {
            return FieldSecurity.Unknown;
        }
        catch (COMException)
        {
            return FieldSecurity.Unknown;
        }
        catch (InvalidOperationException)
        {
            return FieldSecurity.Unknown;
        }
    }

    private static bool IsWithin(AutomationElement element, AutomationElement ancestor)
    {
        var walker = TreeWalker.ControlViewWalker;
        AutomationElement? current = element;

        for (var depth = 0; depth < 64 && current is not null; depth++)
        {
            if (current.Equals(ancestor))
            {
                return true;
            }

            current = walker.GetParent(current);
        }

        return false;
    }
}
