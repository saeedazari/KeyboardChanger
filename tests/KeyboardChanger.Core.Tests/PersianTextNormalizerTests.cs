using KeyboardChanger.Core.Text;

namespace KeyboardChanger.Core.Tests;

public class PersianTextNormalizerTests
{
    [Theory]
    [InlineData("كتاب", "کتاب")]              // Arabic kaf -> Persian keheh
    [InlineData("\u064A", "\u06CC")]          // Arabic yeh -> Persian yeh
    [InlineData("\u0649", "\u06CC")]          // alef maksura -> Persian yeh
    [InlineData("\u0660\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668\u0669", "۰۱۲۳۴۵۶۷۸۹")]
    [InlineData("مي‌شود", "می‌شود")]          // ZWNJ preserved
    [InlineData("مُحَمَّد", "مُحَمَّد")]        // harakat preserved
    [InlineData("hello world", "hello world")]
    [InlineData("", "")]
    public void Normalizes_arabic_variants_to_persian_forms(string input, string expected) =>
        Assert.Equal(expected, PersianTextNormalizer.Normalize(input));

    [Fact]
    public void Normalization_is_idempotent_and_length_preserving()
    {
        const string input = "كتاب ١٢٣ مي‌شود";
        string once = PersianTextNormalizer.Normalize(input);
        Assert.Equal(once, PersianTextNormalizer.Normalize(once));
        Assert.Equal(input.Length, once.Length);
    }

    [Fact]
    public void Normalization_leaves_non_persian_text_untouched()
    {
        const string english = "The quick brown fox jumps over the lazy dog.";
        Assert.Equal(english, PersianTextNormalizer.Normalize(english));
    }

    [Fact]
    public void Null_input_is_rejected() =>
        Assert.Throws<ArgumentNullException>(() => PersianTextNormalizer.Normalize(null!));
}
