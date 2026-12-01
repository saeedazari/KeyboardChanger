using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// Parses keyboard layout tables in the XML format exported by kbdlayout.info
/// (the same tables Microsoft's KBD*.DLL files contain).
/// </summary>
/// <remarks>
/// Only the 104/105-key main block is imported: scancodes 0x02-0x35 plus the
/// space bar (0x39). Numpad keys, function keys and the ISO-105 extra key are
/// excluded so that one character has one canonical key state. Results that
/// depend on modifiers other than Shift, results that are only reachable through
/// a VK alias (numpad) and multi-character ligatures are ignored. Shift+CapsLock
/// combinations are not imported because the converter works on already typed
/// text and applies its own case policy.
/// </remarks>
public static class KeyboardLayoutXmlLoader
{
    private const string ShiftModifier = "VK_SHIFT";

    /// <summary>Parses layout XML and builds a <see cref="KeyboardLayout"/>.</summary>
    public static KeyboardLayout Parse(string xml, string id, string name, string languageTag)
    {
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageTag);

        XDocument document;
        try
        {
            document = XDocument.Parse(xml, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            throw new KeyboardLayoutDataException($"Keyboard layout XML for '{name}' is not valid XML.", exception);
        }

        var entries = new List<KeyboardLayoutEntry>(96);

        foreach (var keyElement in document.Descendants("PK"))
        {
            if (!TryGetMainBlockScancode(keyElement, out int scancode))
            {
                continue;
            }

            foreach (var resultElement in keyElement.Elements("Result"))
            {
                // Alternative result for a virtual-key alias, e.g. numpad digits.
                if (resultElement.Attribute("VK") is not null)
                {
                    continue;
                }

                var modifiers = (string?)resultElement.Attribute("With");
                bool shifted;
                if (modifiers is null)
                {
                    shifted = false;
                }
                else if (modifiers == ShiftModifier)
                {
                    shifted = true;
                }
                else
                {
                    // Ctrl/Alt/AltGr/CapsLock results are not single-shift characters.
                    continue;
                }

                // The Text attribute is the character; TextCodepoints results carry
                // control characters or dead-key placeholders.
                var text = (string?)resultElement.Attribute("Text");
                if (text is null || text.Length != 1)
                {
                    // Skip ligatures such as the Iranian rial sign.
                    continue;
                }

                char character = text[0];
                if (char.IsControl(character))
                {
                    continue;
                }

                entries.Add(new KeyboardLayoutEntry(character, new PhysicalKey((byte)scancode, shifted)));
            }
        }

        return KeyboardLayout.FromEntries(id, name, languageTag, entries);
    }

    /// <summary>Loads and parses a layout XML file from disk.</summary>
    public static KeyboardLayout FromFile(string path, string id, string name, string languageTag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string xml;
        try
        {
            xml = File.ReadAllText(path, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new KeyboardLayoutDataException($"Could not read keyboard layout file '{path}'.", exception);
        }

        return Parse(xml, id, name, languageTag);
    }

    internal static KeyboardLayout LoadEmbeddedResource(
        Assembly assembly,
        string resourceName,
        string id,
        string name,
        string languageTag)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new KeyboardLayoutDataException(
                $"Embedded keyboard layout resource '{resourceName}' was not found in assembly '{assembly.GetName().Name}'.");

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return Parse(reader.ReadToEnd(), id, name, languageTag);
    }

    private static bool TryGetMainBlockScancode(XElement keyElement, out int scancode)
    {
        scancode = -1;

        var raw = (string?)keyElement.Attribute("SC");
        if (raw is null ||
            !int.TryParse(raw, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int parsed))
        {
            return false;
        }

        // 0x02-0x35 is the alphanumeric block, 0x39 is the space bar.
        bool isMainBlock = parsed is >= 0x02 and <= 0x35 or 0x39;
        if (!isMainBlock)
        {
            return false;
        }

        scancode = parsed;
        return true;
    }
}
