using KeyboardChanger.Core.Dictionaries;

namespace KeyboardChanger.Core.Tests;

public sealed class LanguageDictionaryTests
{
    [Fact]
    public void Embedded_dictionaries_are_present_and_large()
    {
        LanguageDictionary english = LanguageDictionaryLoader.Get(Language.English);
        LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);

        Assert.False(english.IsEmpty);
        Assert.False(persian.IsEmpty);
        Assert.True(english.Count > 30_000, $"English dictionary has only {english.Count} words.");
        Assert.True(persian.Count > 30_000, $"Persian dictionary has only {persian.Count} words.");
    }

    [Fact]
    public void Get_returns_the_same_cached_instance()
    {
        Assert.Same(
            LanguageDictionaryLoader.Get(Language.English),
            LanguageDictionaryLoader.Get(Language.English));
        Assert.Same(
            LanguageDictionaryLoader.Get(Language.Persian),
            LanguageDictionaryLoader.Get(Language.Persian));
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("Hello")]
    [InlineData("HELLO")]
    [InlineData("computer")]
    [InlineData("the")]
    [InlineData("and")]
    public void English_dictionary_contains_common_words_case_insensitively(string word)
    {
        Assert.True(LanguageDictionaryLoader.Get(Language.English).Contains(word));
    }

    [Theory]
    [InlineData("سلام")]
    [InlineData("کتاب")]
    [InlineData("خوبی")]
    [InlineData("كتاب")] // Arabic kaf, normalised to ک
    public void Persian_dictionary_contains_common_words_including_arabic_variants(string word)
    {
        Assert.True(LanguageDictionaryLoader.Get(Language.Persian).Contains(word));
    }

    [Theory]
    [InlineData("zzzqqq")]
    [InlineData("qqqq")]
    [InlineData("xylophoniczzz")]
    public void English_dictionary_rejects_nonsense(string word)
    {
        Assert.False(LanguageDictionaryLoader.Get(Language.English).Contains(word));
    }

    [Fact]
    public void Persian_dictionary_rejects_latin_and_digits()
    {
        LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);

        Assert.False(persian.Contains("hello"));
        Assert.False(persian.Contains("۱۲۳"));
    }

    [Fact]
    public void Every_english_word_is_a_normalised_ascii_word_with_a_positive_tier()
    {
        LanguageDictionary english = LanguageDictionaryLoader.Get(Language.English);

        foreach (string word in english.EnumerateWords())
        {
            Assert.InRange(word.Length, DictionaryWordNormalizer.MinimumWordLength, DictionaryWordNormalizer.MaximumWordLength);
            Assert.All(word, character => Assert.InRange(character, 'a', 'z'));
            Assert.True(english.TryGetTier(word, out int tier));
            Assert.InRange(tier, 1, english.MaximumTier);
        }
    }

    [Fact]
    public void Every_persian_word_contains_only_persian_letters()
    {
        LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);

        foreach (string word in persian.EnumerateWords())
        {
            Assert.InRange(word.Length, DictionaryWordNormalizer.MinimumWordLength, DictionaryWordNormalizer.MaximumWordLength);
            Assert.DoesNotContain('\u200C', word); // ZWNJ is folded away
            Assert.DoesNotContain('\u200D', word);
            Assert.DoesNotContain(' ', word);
            Assert.DoesNotContain('\u0643', word); // Arabic kaf
            Assert.DoesNotContain('\u064A', word); // Arabic yeh
        }
    }

    [Fact]
    public void Words_are_enumerated_in_ordinal_order()
    {
        LanguageDictionary english = LanguageDictionaryLoader.Get(Language.English);
        string[] words = english.EnumerateWords().ToArray();

        Assert.Equal(words.OrderBy(word => word, StringComparer.Ordinal), words);
    }

    [Fact]
    public void Common_words_use_the_lowest_tier()
    {
        LanguageDictionary english = LanguageDictionaryLoader.Get(Language.English);
        LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);

        Assert.True(english.TryGetTier("the", out int englishTier));
        Assert.Equal(1, englishTier);
        Assert.True(persian.TryGetTier("و", out int persianTier) || persian.TryGetTier("که", out persianTier));
        Assert.Equal(1, persianTier);
    }

    [Fact]
    public void Normalizer_folds_case_zwnj_and_arabic_variants()
    {
        Assert.True(DictionaryWordNormalizer.TryNormalize(Language.English, "  Hello ", out string english));
        Assert.Equal("hello", english);

        Assert.True(DictionaryWordNormalizer.TryNormalize(Language.Persian, "می‌خواهم", out string persian));
        Assert.Equal("میخواهم", persian);

        Assert.True(DictionaryWordNormalizer.TryNormalize(Language.Persian, "كتاب", out string arabicKaf));
        Assert.Equal("کتاب", arabicKaf);

        Assert.True(DictionaryWordNormalizer.TryNormalize(Language.Persian, "٣", out _) == false);
    }

    [Theory]
    [InlineData(Language.English, "a")]
    [InlineData(Language.English, "hello world")]
    [InlineData(Language.English, "hello!")]
    [InlineData(Language.English, "123")]
    [InlineData(Language.Persian, "س")]
    [InlineData(Language.Persian, "سلام دنیا")]
    [InlineData(Language.Persian, "سلام1")]
    [InlineData(Language.Persian, "")]
    public void Normalizer_rejects_non_words(Language language, string raw)
    {
        Assert.False(DictionaryWordNormalizer.TryNormalize(language, raw, out _));
    }

    [Fact]
    public void Parser_skips_malformed_lines_and_reports_how_many()
    {
        const string text = """
            # comment line
            hello	1
            world	2

            no-tab-here
            missingtier	
            badtier	x
            zerotier	0
            spaced word	3
            a	1
            Hello	3
            """;

        using var reader = new StringReader(text);
        LanguageDictionary dictionary = LanguageDictionaryLoader.Parse(reader, Language.English, out int rejected);

        Assert.Equal(6, rejected);
        Assert.Equal(2, dictionary.Count);
        Assert.True(dictionary.TryGetTier("hello", out int tier));
        Assert.Equal(1, tier);
        Assert.True(dictionary.Contains("world"));
    }

    [Fact]
    public void Parser_keeps_the_most_common_tier_on_duplicates()
    {
        using var reader = new StringReader("word\t5\nword\t2\nword\t4\n");
        LanguageDictionary dictionary = LanguageDictionaryLoader.Parse(reader, Language.English, out int rejected);

        Assert.Equal(0, rejected);
        Assert.Equal(1, dictionary.Count);
        Assert.True(dictionary.TryGetTier("word", out int tier));
        Assert.Equal(2, tier);
    }

    [Fact]
    public void Create_rejects_non_positive_tiers()
    {
        var entries = new[] { new KeyValuePair<string, int>("word", 0) };

        Assert.Throws<ArgumentOutOfRangeException>(() => LanguageDictionary.Create(Language.English, entries));
    }

    [Fact]
    public void Empty_dictionary_never_contains_anything()
    {
        LanguageDictionary empty = LanguageDictionary.Empty(Language.English);

        Assert.True(empty.IsEmpty);
        Assert.Equal(0, empty.MaximumTier);
        Assert.False(empty.Contains("hello"));
    }
}
