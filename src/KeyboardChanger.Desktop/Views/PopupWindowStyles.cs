using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KeyboardChanger.Desktop.Views;

/// <summary>
/// Window styles for the suggestion popup. It must never activate: taking focus away from the
/// editor would change the foreground window, and the replacement would then be refused as stale.
/// </summary>
internal static class PopupWindowStyles
{
    private const int ExtendedStyleIndex = -20;
    private const int NoActivate = 0x08000000;
    private const int ToolWindow = 0x00000080;

    public static void MakeNonActivating(Window window)
    {
        IntPtr handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        long style = GetWindowLongPtr(handle, ExtendedStyleIndex).ToInt64();
        SetWindowLongPtr(handle, ExtendedStyleIndex, new IntPtr(style | NoActivate | ToolWindow));
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);
}
