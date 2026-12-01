using System.ComponentModel;
using System.Runtime.InteropServices;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>Raises a boundary event when the foreground window, focus or caret may change.</summary>
internal sealed class ForegroundAndClickWatcher : IDisposable
{
    private readonly NativeMethods.WinEventDelegate _winEventCallback;
    private readonly NativeMethods.LowLevelMouseProc _mouseCallback;

    private IntPtr _winEventHook;
    private IntPtr _focusHook;
    private IntPtr _mouseHook;

    public ForegroundAndClickWatcher()
    {
        _winEventCallback = OnForegroundChanged;
        _mouseCallback = OnMouseCallback;
    }

    public event EventHandler<InputBoundaryEventArgs>? BoundaryDetected;

    public void Install()
    {
        if (_winEventHook == IntPtr.Zero)
        {
            _winEventHook = NativeMethods.SetWinEventHook(
                NativeMethods.EventSystemForeground,
                NativeMethods.EventSystemForeground,
                IntPtr.Zero,
                _winEventCallback,
                0,
                0,
                NativeMethods.WineventOutOfContext | NativeMethods.WineventSkipOwnProcess);

            if (_winEventHook == IntPtr.Zero)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "SetWinEventHook(EVENT_SYSTEM_FOREGROUND) failed.");
            }
        }

        if (_focusHook == IntPtr.Zero)
        {
            _focusHook = NativeMethods.SetWinEventHook(
                NativeMethods.EventObjectFocus,
                NativeMethods.EventObjectFocus,
                IntPtr.Zero,
                _winEventCallback,
                0,
                0,
                NativeMethods.WineventOutOfContext | NativeMethods.WineventSkipOwnProcess);

            if (_focusHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetWinEventHook(EVENT_OBJECT_FOCUS) failed.");
            }
        }

        if (_mouseHook == IntPtr.Zero)
        {
            _mouseHook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WhMouseLl,
                _mouseCallback,
                NativeMethods.GetModuleHandle(null),
                0);

            if (_mouseHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetWindowsHookEx(WH_MOUSE_LL) failed.");
            }
        }
    }

    public void Uninstall()
    {
        if (_focusHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_focusHook);
            _focusHook = IntPtr.Zero;
        }

        if (_winEventHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_winEventHook);
            _winEventHook = IntPtr.Zero;
        }

        if (_mouseHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
    }

    public void Dispose() => Uninstall();

    private void OnForegroundChanged(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        if (foreground == IntPtr.Zero ||
            (hwnd != foreground &&
             (eventType != NativeMethods.EventObjectFocus || !NativeMethods.IsChild(foreground, hwnd))))
        {
            // A popup or background window can raise an accessibility focus event without
            // changing the focused editor. Keep the tracked text in the foreground window.
            return;
        }

        Raise((long)foreground, focusChanged: true);
    }

    private IntPtr OnMouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = (int)wParam;
            bool released = message is NativeMethods.WmLeftButtonUp
                or NativeMethods.WmRightButtonUp
                or NativeMethods.WmMiddleButtonUp;
            if (released || message is NativeMethods.WmLeftButtonDown
                or NativeMethods.WmRightButtonDown or NativeMethods.WmMiddleButtonDown)
            {
                var data = Marshal.PtrToStructure<NativeMethods.MsllHookStruct>(lParam);
                IntPtr clickedWindow = NativeMethods.WindowFromPoint(data.Point);
                NativeMethods.GetWindowThreadProcessId(clickedWindow, out uint processId);
                if (processId != (uint)Environment.ProcessId)
                {
                    Raise((long)NativeMethods.GetForegroundWindow(), focusChanged: released);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private void Raise(long targetId, bool focusChanged = false) =>
        BoundaryDetected?.Invoke(this, new InputBoundaryEventArgs(targetId, focusChanged));
}
