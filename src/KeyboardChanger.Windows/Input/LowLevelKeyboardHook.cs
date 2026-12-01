using System.ComponentModel;
using System.Runtime.InteropServices;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// Thin WH_KEYBOARD_LL wrapper. Reports scancode, virtual key, direction, the injected flag and the
/// foreground window. The delegate is kept in a field so the GC cannot collect it while installed.
/// </summary>
internal sealed class LowLevelKeyboardHook : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _callback;
    private IntPtr _handle;

    public LowLevelKeyboardHook() => _callback = OnKeyCallback;

    public event EventHandler<RawKeyboardEvent>? KeyEvent;

    public bool IsInstalled => _handle != IntPtr.Zero;

    public void Install()
    {
        if (_handle != IntPtr.Zero)
        {
            return;
        }

        _handle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl,
            _callback,
            NativeMethods.GetModuleHandle(null),
            0);

        if (_handle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SetWindowsHookEx(WH_KEYBOARD_LL) failed.");
        }
    }

    public void Uninstall()
    {
        if (_handle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnhookWindowsHookEx(_handle);
        _handle = IntPtr.Zero;
    }

    public void Dispose() => Uninstall();

    private IntPtr OnKeyCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = (int)wParam;
            var isKeyDown = message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown;
            var isKeyUp = message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp;

            if (isKeyDown || isKeyUp)
            {
                var data = Marshal.PtrToStructure<NativeMethods.KbdLlHookStruct>(lParam);
                var injected =
                    (data.Flags & (NativeMethods.LlkhfInjected | NativeMethods.LlkhfLowerIlInjected)) != 0;

                var raw = new RawKeyboardEvent(
                        (int)data.VirtualKeyCode,
                        (int)data.ScanCode,
                        isKeyDown,
                        injected,
                        (long)NativeMethods.GetForegroundWindow());
                KeyEvent?.Invoke(this, raw);
                if (raw.Handled)
                {
                    return new IntPtr(1);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_handle, nCode, wParam, lParam);
    }
}
