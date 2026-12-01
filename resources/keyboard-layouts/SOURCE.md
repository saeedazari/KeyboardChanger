# Keyboard layout data — source and license notes

The three XML files in this folder are the key tables of the keyboards that
Windows ships for the US English and Persian (fa-IR) input languages.

| File | Windows layout | Layout file | KLID | Table version |
| --- | --- | --- | --- | --- |
| `kbdus.xml` | US English | `KBDUS.DLL` | `00000409` | 10.0.29667.1000 |
| `kbdfar.xml` | Persian (Standard) | `KBDFAR.DLL` | `00050429` | 10.0.29667.1000 |
| `kbdfa.xml` | Persian | `KBDFA.DLL` | `00000429` | 10.0.29667.1000 |

## Where the data comes from

The tables were downloaded on 2026-11-21 from **kbdlayout.info**, which extracts
the internal tables of the Microsoft keyboard layout DLLs:

- https://kbdlayout.info/kbdus/download/xml
- https://kbdlayout.info/kbdfar/download/xml
- https://kbdlayout.info/kbdfa/download/xml

kbdlayout.info is maintained by Jan Kučera. The mapping data itself is factual
interoperability information taken from the keyboard driver that is installed on
every Windows machine; the XML packaging is kbdlayout.info's. If you intend to
redistribute this repository commercially, review that site's terms and, if
needed, regenerate the three files from the local `KBD*.DLL` copies with the
script below — the mapping data is identical.

## Refreshing the tables

```bash
./tools/fetch-keyboard-layouts.sh
```

The script downloads the three XML files into this folder and the build embeds
them into `KeyboardChanger.Core`. No network access is required at runtime.

## What the loader uses

Only single-character results of the main keyboard block are imported:

- scancodes `0x02`–`0x35` (number row, letters, punctuation) and `0x39` (space);
- the unshifted and `VK_SHIFT` result of every key;
- results that depend on Ctrl, Alt, AltGr or CapsLock are skipped, because the
  converter works on already typed text and applies its own case policy;
- multi-character results (for example the Iranian rial sign on `Shift+4` of the
  Persian layouts) and numpad/F-key/ISO-105-only keys are skipped.

The consequence is exact, testable per-key behaviour: `tests/KeyboardChanger.Core.Tests/KeyboardLayoutDataTests.cs`
asserts every main-block key of all three layouts against these tables.
