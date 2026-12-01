using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Tests;

/// <summary>
/// Verifies the embedded layout tables against the authoritative Windows
/// KBD*.DLL tables. Every key of the main block, in both shift states, is
/// asserted explicitly rather than derived from the parser under test.
/// </summary>
public class KeyboardLayoutDataTests
{
    // Set 1 scancodes of the main alphanumeric block.
    private const byte D1 = 0x02;
    private const byte D2 = 0x03;
    private const byte D3 = 0x04;
    private const byte D4 = 0x05;
    private const byte D5 = 0x06;
    private const byte D6 = 0x07;
    private const byte D7 = 0x08;
    private const byte D8 = 0x09;
    private const byte D9 = 0x0A;
    private const byte D0 = 0x0B;
    private const byte Minus = 0x0C;
    private const byte Equal = 0x0D;
    private const byte Q = 0x10;
    private const byte W = 0x11;
    private const byte E = 0x12;
    private const byte R = 0x13;
    private const byte T = 0x14;
    private const byte Y = 0x15;
    private const byte U = 0x16;
    private const byte I = 0x17;
    private const byte O = 0x18;
    private const byte P = 0x19;
    private const byte LeftBracket = 0x1A;
    private const byte RightBracket = 0x1B;
    private const byte A = 0x1E;
    private const byte S = 0x1F;
    private const byte D = 0x20;
    private const byte F = 0x21;
    private const byte G = 0x22;
    private const byte H = 0x23;
    private const byte J = 0x24;
    private const byte K = 0x25;
    private const byte L = 0x26;
    private const byte Semicolon = 0x27;
    private const byte Quote = 0x28;
    private const byte Backtick = 0x29;
    private const byte Backslash = 0x2B;
    private const byte Z = 0x2C;
    private const byte X = 0x2D;
    private const byte C = 0x2E;
    private const byte V = 0x2F;
    private const byte B = 0x30;
    private const byte N = 0x31;
    private const byte M = 0x32;
    private const byte Comma = 0x33;
    private const byte Period = 0x34;
    private const byte Slash = 0x35;
    private const byte Space = 0x39;

    private static readonly byte[] MainBlockScancodes =
    [
        D1, D2, D3, D4, D5, D6, D7, D8, D9, D0, Minus, Equal,
        Q, W, E, R, T, Y, U, I, O, P, LeftBracket, RightBracket,
        A, S, D, F, G, H, J, K, L, Semicolon, Quote, Backtick, Backslash,
        Z, X, C, V, B, N, M, Comma, Period, Slash, Space,
    ];

    // ---------------------------------------------------------------- US English

    public static TheoryData<byte, string?, string?> UsEnglishKeys() => new()
    {
        { D1, "1", "!" }, { D2, "2", "@" }, { D3, "3", "#" }, { D4, "4", "$" }, { D5, "5", "%" },
        { D6, "6", "^" }, { D7, "7", "&" }, { D8, "8", "*" }, { D9, "9", "(" }, { D0, "0", ")" },
        { Minus, "-", "_" }, { Equal, "=", "+" },
        { Q, "q", "Q" }, { W, "w", "W" }, { E, "e", "E" }, { R, "r", "R" }, { T, "t", "T" },
        { Y, "y", "Y" }, { U, "u", "U" }, { I, "i", "I" }, { O, "o", "O" }, { P, "p", "P" },
        { LeftBracket, "[", "{" }, { RightBracket, "]", "}" },
        { A, "a", "A" }, { S, "s", "S" }, { D, "d", "D" }, { F, "f", "F" }, { G, "g", "G" },
        { H, "h", "H" }, { J, "j", "J" }, { K, "k", "K" }, { L, "l", "L" },
        { Semicolon, ";", ":" }, { Quote, "'", "\"" }, { Backtick, "`", "~" }, { Backslash, "\\", "|" },
        { Z, "z", "Z" }, { X, "x", "X" }, { C, "c", "C" }, { V, "v", "V" }, { B, "b", "B" },
        { N, "n", "N" }, { M, "m", "M" },
        { Comma, ",", "<" }, { Period, ".", ">" }, { Slash, "/", "?" },
        { Space, " ", " " },
    };

    // -------------------------------------------------- Persian (Standard), fa-IR

    public static TheoryData<byte, string?, string?> PersianStandardKeys() => new()
    {
        // Persian digits on the number row; Shift+4 is the multi-character rial ligature.
        { D1, "۱", "!" }, { D2, "۲", "٬" }, { D3, "۳", "٫" }, { D4, "۴", null },
        { D5, "۵", "٪" }, { D6, "۶", "×" }, { D7, "۷", "،" }, { D8, "۸", "*" }, { D9, "۹", ")" }, { D0, "۰", "(" },
        { Minus, "-", "ـ" }, { Equal, "=", "+" },
        { Q, "ض", "\u0652" }, { W, "ص", "\u064C" }, { E, "ث", "\u064D" }, { R, "ق", "\u064B" },
        { T, "ف", "\u064F" }, { Y, "غ", "\u0650" }, { U, "ع", "\u064E" }, { I, "ه", "\u0651" },
        { O, "خ", "]" }, { P, "ح", "[" },
        { LeftBracket, "ج", "}" }, { RightBracket, "چ", "{" },
        { A, "ش", "ؤ" }, { S, "س", "ئ" }, { D, "ی", "ي" }, { F, "ب", "إ" }, { G, "ل", "أ" },
        { H, "ا", "آ" }, { J, "ت", "ة" }, { K, "ن", "»" }, { L, "م", "«" },
        { Semicolon, "ک", ":" }, { Quote, "گ", "؛" }, { Backtick, "\u200D", "\u200D" },
        { Backslash, "\\", "|" },
        { Z, "ظ", "ك" }, { X, "ط", "ط" }, { C, "ز", "ژ" }, { V, "ر", "\u0670" }, { B, "ذ", "\u200C" },
        { N, "د", "\u0654" }, { M, "پ", "ء" },
        { Comma, "و", ">" }, { Period, ".", "<" }, { Slash, "/", "؟" },
        { Space, " ", "\u200C" },
    };

    // --------------------------------------------------- Persian (legacy), fa-IR

    public static TheoryData<byte, string?, string?> PersianLegacyKeys() => new()
    {
        // The legacy layout types ASCII digits; Shift+R is the rial ligature.
        { D1, "1", "!" }, { D2, "2", "@" }, { D3, "3", "#" }, { D4, "4", "$" }, { D5, "5", "%" },
        { D6, "6", "^" }, { D7, "7", "&" }, { D8, "8", "*" }, { D9, "9", ")" }, { D0, "0", "(" },
        { Minus, "-", "_" }, { Equal, "=", "+" },
        { Q, "ض", "\u064B" }, { W, "ص", "\u064C" }, { E, "ث", "\u064D" }, { R, "ق", null },
        { T, "ف", "،" }, { Y, "غ", "؛" }, { U, "ع", "," }, { I, "ه", "]" }, { O, "خ", "[" },
        { P, "ح", "\\" },
        { LeftBracket, "ج", "}" }, { RightBracket, "چ", "{" },
        { A, "ش", "\u064E" }, { S, "س", "\u064F" }, { D, "ی", "\u0650" }, { F, "ب", "\u0651" },
        { G, "ل", "ۀ" }, { H, "ا", "آ" }, { J, "ت", "ـ" }, { K, "ن", "«" }, { L, "م", "»" },
        { Semicolon, "ک", ":" }, { Quote, "گ", "\"" }, { Backtick, "÷", "×" },
        { Backslash, "پ", "|" },
        { Z, "ظ", "ة" }, { X, "ط", "ي" }, { C, "ز", "ژ" }, { V, "ر", "ؤ" }, { B, "ذ", "إ" },
        { N, "د", "أ" }, { M, "ئ", "ء" },
        { Comma, "و", "<" }, { Period, ".", ">" }, { Slash, "/", "؟" },
        { Space, " ", " " },
    };

    [Theory]
    [MemberData(nameof(UsEnglishKeys))]
    public void UsEnglish_matches_the_windows_kbdus_table(byte scancode, string? normal, string? shifted) =>
        AssertKey(KeyboardLayouts.UsEnglish, scancode, normal, shifted);

    [Theory]
    [MemberData(nameof(PersianStandardKeys))]
    public void PersianStandard_matches_the_windows_kbdfar_table(byte scancode, string? normal, string? shifted) =>
        AssertKey(KeyboardLayouts.PersianStandard, scancode, normal, shifted);

    [Theory]
    [MemberData(nameof(PersianLegacyKeys))]
    public void PersianLegacy_matches_the_windows_kbdfa_table(byte scancode, string? normal, string? shifted) =>
        AssertKey(KeyboardLayouts.PersianLegacy, scancode, normal, shifted);

    [Fact]
    public void Every_layout_has_every_main_block_key_unshifted()
    {
        foreach (var layout in AllLayouts())
        {
            foreach (byte scancode in MainBlockScancodes)
            {
                Assert.True(
                    layout.TryGetCharacter(new PhysicalKey(scancode, false), out _),
                    $"{layout} is missing 0x{scancode:X2}");
            }
        }
    }

    [Fact]
    public void Mapping_counts_reflect_the_two_rial_ligature_keys()
    {
        Assert.Equal(96, KeyboardLayouts.UsEnglish.MappingCount);                 // 48 keys x 2 shift states
        Assert.Equal(95, KeyboardLayouts.PersianStandard.MappingCount);           // Shift+4 is the rial ligature
        Assert.Equal(95, KeyboardLayouts.PersianLegacy.MappingCount);             // Shift+R is the rial ligature

        Assert.False(KeyboardLayouts.PersianStandard.TryGetCharacter(new PhysicalKey(D4, true), out _));
        Assert.False(KeyboardLayouts.PersianLegacy.TryGetCharacter(new PhysicalKey(R, true), out _));
    }

    [Fact]
    public void Layouts_contain_the_expected_number_of_distinct_characters()
    {
        // Mapping count minus characters that two key states produce.
        Assert.Equal(95, KeyboardLayouts.UsEnglish.DistinctCharacterCount);        // space twice
        Assert.Equal(92, KeyboardLayouts.PersianStandard.DistinctCharacterCount);  // ZWNJ twice, ZWJ twice, ط twice
        Assert.Equal(94, KeyboardLayouts.PersianLegacy.DistinctCharacterCount);    // space twice
    }

    [Fact]
    public void UsEnglish_covers_every_printable_ascii_character()
    {
        for (char character = (char)0x20; character <= (char)0x7E; character++)
        {
            Assert.True(KeyboardLayouts.UsEnglish.TryGetKey(character, out _), $"US layout is missing U+{(int)character:X4}.");
            Assert.NotEmpty(KeyboardLayouts.UsEnglish.GetKeys(character));
        }
    }

    [Fact]
    public void Persian_standard_lists_its_ambiguous_characters()
    {
        Assert.Equal(new[] { 'ط', '\u200C', '\u200D' }, KeyboardLayouts.PersianStandard.AmbiguousCharacters);
        Assert.Equal(2, KeyboardLayouts.PersianStandard.GetKeys('\u200C').Count); // Shift+B and Shift+Space
        Assert.Equal(2, KeyboardLayouts.PersianStandard.GetKeys('\u200D').Count); // backquote, both shift states
        Assert.Equal(2, KeyboardLayouts.PersianStandard.GetKeys('ط').Count);
    }

    [Fact]
    public void Persian_legacy_and_us_list_the_space_collision()
    {
        Assert.Equal(new[] { ' ' }, KeyboardLayouts.PersianLegacy.AmbiguousCharacters);
        Assert.Equal(new[] { ' ' }, KeyboardLayouts.UsEnglish.AmbiguousCharacters);
    }

    [Fact]
    public void Loader_ignores_numpad_function_and_iso_extra_keys()
    {
        foreach (var layout in AllLayouts())
        {
            Assert.False(layout.KeyMap.ContainsKey(new PhysicalKey(0x47, false)), "numpad 7 must not be mapped");
            Assert.False(layout.KeyMap.ContainsKey(new PhysicalKey(0x53, false)), "numpad decimal must not be mapped");
            Assert.False(layout.KeyMap.ContainsKey(new PhysicalKey(0x37, false)), "numpad multiply must not be mapped");
            Assert.False(layout.KeyMap.ContainsKey(new PhysicalKey(0x56, false)), "ISO-105 extra key must not be mapped");
            Assert.False(layout.KeyMap.ContainsKey(new PhysicalKey(0x3B, false)), "F1 must not be mapped");
        }
    }

    [Fact]
    public void Default_persian_layout_is_persian_standard() =>
        Assert.Same(KeyboardLayouts.PersianStandard, KeyboardLayouts.DefaultPersian);

    [Fact]
    public void FromEntries_rejects_control_characters_and_duplicate_key_states()
    {
        var layout = KeyboardLayout.FromEntries("test", "Test", "xx", new[]
        {
            new KeyboardLayoutEntry('a', new PhysicalKey(0x1E, false)),
            new KeyboardLayoutEntry('b', new PhysicalKey(0x1E, false)),
            new KeyboardLayoutEntry('c', new PhysicalKey(0x30, false)),
            new KeyboardLayoutEntry('\n', new PhysicalKey(0x1C, false)),
            new KeyboardLayoutEntry('d', new PhysicalKey(0x20, false)),
            new KeyboardLayoutEntry('e', new PhysicalKey(0x20, true)),
            new KeyboardLayoutEntry('f', new PhysicalKey(0x20, true)),
        });

        Assert.Equal(4, layout.MappingCount);
        Assert.True(layout.TryGetCharacter(new PhysicalKey(0x1E, false), out char first));
        Assert.Equal('a', first);
        Assert.False(layout.TryGetKey('\n', out _));
        Assert.False(layout.TryGetKey('b', out _));
        Assert.Single(layout.GetKeys('d'));
        Assert.Single(layout.GetKeys('e'));
    }

    [Fact]
    public void FromEntries_requires_mappings()
    {
        Assert.Throws<KeyboardLayoutDataException>(() =>
            KeyboardLayout.FromEntries("test", "Test", "xx", Array.Empty<KeyboardLayoutEntry>()));
    }

    [Fact]
    public void Parsing_malformed_xml_reports_a_layout_data_error() =>
        Assert.Throws<KeyboardLayoutDataException>(() =>
            KeyboardLayoutXmlLoader.Parse("<KeyboardLayout><PK", "00000409", "Broken", "en-US"));

    private static void AssertKey(KeyboardLayout layout, byte scancode, string? normal, string? shifted)
    {
        AssertKeyState(layout, new PhysicalKey(scancode, false), normal);
        AssertKeyState(layout, new PhysicalKey(scancode, true), shifted);
    }

    private static void AssertKeyState(KeyboardLayout layout, PhysicalKey key, string? expected)
    {
        if (expected is null)
        {
            Assert.False(layout.TryGetCharacter(key, out char unexpected), $"{layout} unexpectedly maps {key} to '{unexpected}'.");
            return;
        }

        Assert.True(layout.TryGetCharacter(key, out char actual), $"{layout} does not map {key}.");
        Assert.Equal(expected, actual.ToString());
    }

    private static IEnumerable<KeyboardLayout> AllLayouts()
    {
        yield return KeyboardLayouts.UsEnglish;
        yield return KeyboardLayouts.PersianStandard;
        yield return KeyboardLayouts.PersianLegacy;
    }
}
