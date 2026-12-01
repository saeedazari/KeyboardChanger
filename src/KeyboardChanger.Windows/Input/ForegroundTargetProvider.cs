using KeyboardChanger.Core.Input;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// The foreground window as the raw key events report it: the same handle the hook stores as the
/// event target, so replacement and undo can compare them directly.
/// </summary>
public sealed class ForegroundTargetProvider : IForegroundTargetProvider
{
    public long ForegroundTargetId => (long)NativeMethods.GetForegroundWindow();
}
