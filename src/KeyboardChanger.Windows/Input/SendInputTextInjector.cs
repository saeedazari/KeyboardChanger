using System.Globalization;
using System.Runtime.InteropServices;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Windows.Win32;

namespace KeyboardChanger.Windows.Input;

/// <summary>
/// Types through <c>SendInput</c> with <c>KEYEVENTF_UNICODE</c>: no clipboard, no synthetic
/// virtual-key translation, no dependence on the active layout. The events carry the injected
/// flag, so the monitor drops them instead of feeding the buffer with our own output.
/// </summary>
public sealed class SendInputTextInjector : ITextInjector
{
    private const ushort Backspace = 0x08;

    public void DeleteBackwards(int characterCount) => ReplaceBackwards(characterCount, string.Empty);

    public void TypeText(string text) => ReplaceBackwards(0, text);

    public void ReplaceSuffix(string original, string replacement)
    {
        if (original.Any(character => character is '\u200C' or '\u200D' ||
            char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or
                UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark))
        {
            if (!NotepadPlusPlusEditor.TryReplaceSuffix(original, replacement, TypeText))
            {
                EditControlSuffixReplacer.Replace(original, replacement);
            }

            return;
        }

        ReplaceBackwards(original.Length, replacement);
    }

    public void ReplaceBackwards(int characterCount, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (characterCount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(characterCount),
                characterCount,
                "The backspace count cannot be negative.");
        }

        if (characterCount == 0 && text.Length == 0)
        {
            return;
        }

        var inputs = new NativeMethods.Input[checked((characterCount + text.Length) * 2)];

        for (var i = 0; i < characterCount; i++)
        {
            inputs[i * 2] = Key(Backspace, 0, 0);
            inputs[i * 2 + 1] = Key(Backspace, 0, NativeMethods.KeyeventfKeyUp);
        }

        for (var i = 0; i < text.Length; i++)
        {
            int offset = (characterCount + i) * 2;
            char character = text[i];
            inputs[offset] = Key(0, character, NativeMethods.KeyeventfUnicode);
            inputs[offset + 1] = Key(0, character, NativeMethods.KeyeventfUnicode | NativeMethods.KeyeventfKeyUp);
        }

        Send(inputs);
    }

    private static NativeMethods.Input Key(ushort virtualKey, ushort scanCode, uint flags) => new()
    {
        Type = NativeMethods.InputKeyboard,
        Data = new NativeMethods.InputUnion
        {
            Keyboard = new NativeMethods.KeyboardInput
            {
                VirtualKey = virtualKey,
                ScanCode = scanCode,
                Flags = flags,
            },
        },
    };

    private static void Send(NativeMethods.Input[] inputs)
    {
        uint sent = NativeMethods.SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<NativeMethods.Input>());

        if (sent != inputs.Length)
        {
            throw new TextInjectionException(
                $"SendInput inserted {sent} of {inputs.Length} key events (Win32 error {Marshal.GetLastWin32Error()}).");
        }
    }
}
