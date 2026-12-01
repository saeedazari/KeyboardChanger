using KeyboardChanger.Core.Layouts;

namespace KeyboardChanger.Core.Tests;

public class KeyboardLayoutConverterTests
{
    private static readonly KeyboardLayoutConverter EnToFa = KeyboardLayouts.EnglishToPersian();
    private static readonly KeyboardLayoutConverter FaToEn = KeyboardLayouts.PersianToEnglish();

    // ------------------------------------------------------------ English -> Persian

    [Theory]
    [InlineData("sghl", "سلام")]
    [InlineData("sghl o,fd", "سلام خوبی")]
    [InlineData("sghl o,fd chetori", "سلام خوبی زاثفخقه")]
    [InlineData("Sghl o,fd", "سلام خوبی")] // capital letters map like their lowercase keys
    [InlineData("sghl 123", "سلام ۱۲۳")]
    [InlineData("Hello", "اثممخ")]
    public void English_text_maps_to_persian_by_key_position(string input, string expected) =>
        Assert.Equal(expected, EnToFa.Convert(input));

    [Theory]
    [InlineData("?", "؟")]
    [InlineData("[", "ج")]
    [InlineData("]", "چ")]
    [InlineData(";", "ک")]
    [InlineData("'", "گ")]
    [InlineData(",", "و")]
    [InlineData(".", ".")]
    [InlineData("/", "/")]
    [InlineData("\\", "\\")]
    [InlineData("=", "=")]
    [InlineData("-", "-")]
    [InlineData("`", "\u200D")] // the backquote key is ZWJ in Persian (Standard)
    [InlineData(" ", " ")]
    public void English_punctuation_maps_to_the_persian_character_on_the_same_key(string input, string expected) =>
        Assert.Equal(expected, EnToFa.Convert(input));

    [Fact]
    public void Physical_mode_maps_uppercase_letters_to_their_shifted_persian_key()
    {
        var physical = new KeyboardLayoutConverter(
            KeyboardLayouts.UsEnglish,
            KeyboardLayouts.PersianStandard,
            new KeyboardLayoutConverterOptions { TreatLatinUppercaseAsLowercase = false });

        Assert.Equal("ئأآ", physical.Convert("SGH")); // shifted key states: S→ئ, G→أ, H→آ
        Assert.Equal("سلام", EnToFa.Convert("SGHL"));
    }

    [Fact]
    public void English_uppercase_outside_letters_is_untouched()
    {
        Assert.Equal("سلام ۱۲۳ !", EnToFa.Convert("sghl 123 !"));
    }

    // ------------------------------------------------------------ Persian -> English

    [Theory]
    [InlineData("سلام", "sghl")]
    [InlineData("سلام خوبی", "sghl o,fd")]
    [InlineData("پ چ ژ گ ک ی", "m ] C ' ; d")]
    [InlineData("۱۲۳", "123")]
    [InlineData("آ", "H")]
    [InlineData("کتاب", ";jhf")]
    [InlineData("سلام\u200Cها", "sghlBih")] // ZWNJ is physically on Shift+B
    public void Persian_text_maps_to_english_by_key_position(string input, string expected) =>
        Assert.Equal(expected, FaToEn.Convert(input));

    [Fact]
    public void Persian_source_normalization_is_applied_by_the_persian_to_english_converter()
    {
        // Arabic kaf / yeh and Arabic-Indic digits are normalized before mapping.
        Assert.Equal(";jhf", FaToEn.Convert("كتاب"));
        Assert.Equal("d", FaToEn.Convert("\u064A"));
        Assert.Equal("123", FaToEn.Convert("\u0661\u0662\u0663"));
    }

    [Fact]
    public void Persian_source_normalization_can_be_disabled()
    {
        var raw = new KeyboardLayoutConverter(
            KeyboardLayouts.PersianStandard,
            KeyboardLayouts.UsEnglish,
            new KeyboardLayoutConverterOptions { TreatLatinUppercaseAsLowercase = false });

        Assert.Equal("Zjhf", raw.Convert("كتاب"));
        Assert.Equal("\u0661\u0662\u0663", raw.Convert("\u0661\u0662\u0663"));
    }

    // ------------------------------------------------------------ Persian layout variants

    [Fact]
    public void Persian_layout_variant_changes_the_mapping_of_letters_that_moved()
    {
        var standard = KeyboardLayouts.EnglishToPersian(KeyboardLayouts.PersianStandard);
        var legacy = KeyboardLayouts.EnglishToPersian(KeyboardLayouts.PersianLegacy);

        Assert.Equal("پ", standard.Convert("m"));
        Assert.Equal("ئ", legacy.Convert("m"));
        Assert.Equal("\\", standard.Convert("\\")); // backslash stays backslash in Persian (Standard)
        Assert.Equal("پ", legacy.Convert("\\"));    // ... but is پ in the legacy Persian layout
    }

    [Fact]
    public void Legacy_persian_layout_types_ascii_digits_and_has_no_persian_digits()
    {
        var legacy = KeyboardLayouts.EnglishToPersian(KeyboardLayouts.PersianLegacy);
        Assert.Equal("123", legacy.Convert("123"));

        var legacyToEnglish = KeyboardLayouts.PersianToEnglish(KeyboardLayouts.PersianLegacy);
        Assert.Equal("۱۲۳", legacyToEnglish.Convert("۱۲۳")); // not producible by that layout, preserved
    }

    [Fact]
    public void Both_persian_layouts_map_the_common_phrase_identically()
    {
        foreach (var layout in new[] { KeyboardLayouts.PersianStandard, KeyboardLayouts.PersianLegacy })
        {
            Assert.Equal("سلام خوبی", KeyboardLayouts.EnglishToPersian(layout).Convert("sghl o,fd"));
            Assert.Equal("sghl o,fd", KeyboardLayouts.PersianToEnglish(layout).Convert("سلام خوبی"));
        }
    }

    // ------------------------------------------------------------ Preservation and stats

    [Theory]
    [InlineData("sghl o,fd * / - + .")]
    [InlineData("* / - + . sghl o,fd")]
    public void Symbols_typed_with_the_phrase_are_never_dropped(string input)
    {
        string converted = EnToFa.Convert(input);

        Assert.Equal(input.Length, converted.Length);
        foreach (char symbol in "*/-+.")
        {
            Assert.Equal(
                input.Count(character => character == symbol),
                converted.Count(character => character == symbol));
        }
    }

    [Theory]
    [InlineData("🙂")]
    [InlineData("文档")]
    [InlineData("Привет")]
    [InlineData("€ £ ¥")]
    public void Characters_without_a_source_key_are_preserved(string input)
    {
        Assert.Equal(input, EnToFa.ConvertDetailed(input).Text);
    }

    [Fact]
    public void Text_without_any_source_key_reports_every_character_preserved()
    {
        const string input = "文档\n\t🙂";
        var result = EnToFa.ConvertDetailed(input);
        Assert.Equal(input, result.Text);
        Assert.Equal(0, result.MappedCharacterCount);
        Assert.Equal(input.Length, result.PreservedCharacterCount);
    }

    [Fact]
    public void Control_characters_survive_and_do_not_interrupt_conversion()
    {
        Assert.Equal("سلام\n\tط", EnToFa.Convert("sghl\n\tx"));
    }

    [Fact]
    public void Surrogate_pairs_are_preserved_without_corrupting_the_string()
    {
        var result = EnToFa.ConvertDetailed("sghl 🙂");
        Assert.Equal("سلام 🙂", result.Text);
        Assert.Equal(2, result.PreservedCharacterCount);
        Assert.Equal(5, result.MappedCharacterCount);
    }

    [Fact]
    public void Mixed_scripts_convert_only_the_language_that_belongs_to_the_source_layout()
    {
        Assert.Equal("اثممخ دنیا سلام", EnToFa.Convert("hello دنیا sghl"));
    }

    [Fact]
    public void Conversion_never_changes_the_number_of_utf16_code_units()
    {
        foreach (string text in new[] { "sghl o,fd", "🙂 sghl", "文档abc", "a\r\nb" })
        {
            Assert.Equal(text.Length, EnToFa.Convert(text).Length);
            Assert.Equal(text.Length, FaToEn.Convert(text).Length);
        }
    }

    [Fact]
    public void Detailed_result_reports_mapped_changed_and_preserved_counts()
    {
        var result = EnToFa.ConvertDetailed("sghl 123 文档");

        Assert.Equal("سلام ۱۲۳ 文档", result.Text);
        Assert.Equal(9, result.MappedCharacterCount); // 4 letters + 2 spaces + 3 digits
        Assert.Equal(7, result.ChangedCharacterCount); // the two spaces map to themselves
        Assert.Equal(2, result.PreservedCharacterCount);
        Assert.True(result.HasChanges);
        Assert.Equal(new[] { '文', '档' }, result.PreservedCharacters.OrderBy(character => character));
    }

    [Fact]
    public void Unchanged_text_reports_no_changes()
    {
        var result = EnToFa.ConvertDetailed("文档");
        Assert.False(result.HasChanges);
        Assert.Equal(0, result.ChangedCharacterCount);
    }

    [Fact]
    public void Empty_input_is_returned_unchanged()
    {
        Assert.Equal(string.Empty, EnToFa.Convert(string.Empty));
        Assert.Same(ConversionResult.Empty, EnToFa.ConvertDetailed(string.Empty));
    }

    [Fact]
    public void Null_input_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => EnToFa.Convert(null!));
        Assert.Throws<ArgumentNullException>(() => EnToFa.ConvertDetailed(null!));
    }

    [Fact]
    public void Converter_requires_both_layouts()
    {
        Assert.Throws<ArgumentNullException>(() => new KeyboardLayoutConverter(null!, KeyboardLayouts.PersianStandard));
        Assert.Throws<ArgumentNullException>(() => new KeyboardLayoutConverter(KeyboardLayouts.UsEnglish, null!));
    }

    // ------------------------------------------------------------ Stability / round trips

    [Fact]
    public void Converting_to_english_and_back_reproduces_the_persian_text()
    {
        const string persian = "سلام خوبی چطوری؟ ۱۲۳ دفعه";
        var english = FaToEn.Convert(persian);
        var persianAgain = EnToFa.Convert(english);
        Assert.Equal(persian, persianAgain);
    }

    [Fact]
    public void Converting_to_persian_and_back_is_stable_for_plain_english()
    {
        const string english = "hello world 123";
        var persian = EnToFa.Convert(english);
        var englishAgain = FaToEn.Convert(persian);
        var persianAgain = EnToFa.Convert(englishAgain);
        Assert.Equal(persian, persianAgain);
    }

    [Fact]
    public void Repeated_conversion_of_the_same_text_is_deterministic()
    {
        string first = EnToFa.Convert("sghl o,fd chetori");
        for (int iteration = 0; iteration < 100; iteration++)
        {
            Assert.Equal(first, EnToFa.Convert("sghl o,fd chetori"));
        }
    }

    [Fact]
    public void Phonetic_spelling_is_not_the_physical_layout_and_is_documented_as_such()
    {
        // The specification's "slh khoobi" sample is phonetic transliteration.
        // On the real Windows Persian (Standard) layout, s/l/h are س/م/ا, so the
        // physical conversion is different. The correct physical spelling of
        // "سلام خوبی" is "sghl o,fd" (verified above).
        Assert.Equal("سما ناخخذه", EnToFa.Convert("slh khoobi"));
    }
}
