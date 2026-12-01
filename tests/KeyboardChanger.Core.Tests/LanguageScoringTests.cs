using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Scoring;

namespace KeyboardChanger.Core.Tests;

public sealed class WordTokenizerTests
{
    [Fact]
    public void English_tokens_are_lowercased_and_split_on_non_letters()
    {
        IReadOnlyList<string> tokens = WordTokenizer.Tokenize("Hello, WORLD! 123 hello-world", Language.English);

        Assert.Equal(new[] { "hello", "world", "hello", "world" }, tokens);
    }

    [Fact]
    public void English_single_letters_and_digits_are_not_words()
    {
        // "sghl o,fd" is the physical reading of "سلام خوبی"; the single "o" can
        // never be a dictionary word, so it is not counted as a token.
        Assert.Equal(new[] { "sghl", "fd" }, WordTokenizer.Tokenize("sghl o,fd", Language.English));
    }

    [Fact]
    public void Persian_tokens_fold_zwnj_into_one_word()
    {
        IReadOnlyList<string> tokens = WordTokenizer.Tokenize("می‌خواهم بروم", Language.Persian);

        Assert.Equal(new[] { "میخواهم", "بروم" }, tokens);
    }

    [Fact]
    public void Persian_tokens_fold_arabic_variants()
    {
        Assert.Equal(new[] { "کتاب" }, WordTokenizer.Tokenize("كتاب", Language.Persian));
    }

    [Fact]
    public void Persian_digits_separate_tokens_and_are_dropped()
    {
        Assert.Equal(new[] { "سلام", "دنیا" }, WordTokenizer.Tokenize("سلام۱۲ دنیا", Language.Persian));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!?.,;:")]
    [InlineData("123 456")]
    public void Text_without_words_yields_no_tokens(string text)
    {
        Assert.Empty(WordTokenizer.Tokenize(text, Language.English));
        Assert.Empty(WordTokenizer.Tokenize(text, Language.Persian));
    }

    [Fact]
    public void Null_text_yields_no_tokens()
    {
        Assert.Empty(WordTokenizer.Tokenize(null, Language.English));
    }

    [Fact]
    public void Persian_text_is_not_tokenized_as_english_and_vice_versa()
    {
        Assert.Empty(WordTokenizer.Tokenize("سلام خوبی", Language.English));
        Assert.Empty(WordTokenizer.Tokenize("hello world", Language.Persian));
    }
}

public sealed class LanguageScoringEngineTests
{
    [Fact]
    public void Known_words_score_by_tier_weight()
    {
        var engine = StubTierProvider.Engine(
            new StubTierProvider(("the", 1), ("world", 2)),
            new StubTierProvider());

        LanguageScore score = engine.Score("the world", Language.English);

        Assert.Equal(2, score.TokenCount);
        Assert.Equal(2, score.KnownTokenCount);
        // 1.0 + 0.8 over two tokens.
        Assert.Equal(0.9, score.Score, 10);
    }

    [Fact]
    public void Unknown_words_lower_the_score_and_are_counted()
    {
        var engine = StubTierProvider.Engine(
            new StubTierProvider(("the", 1), ("world", 2)),
            new StubTierProvider());

        LanguageScore score = engine.Score("the zzz qqq", Language.English);

        Assert.Equal(3, score.TokenCount);
        Assert.Equal(1, score.KnownTokenCount);
        Assert.Equal(1.0 / 3.0, score.Score, 10);
    }

    [Fact]
    public void Text_with_only_unknown_words_scores_zero()
    {
        var engine = StubTierProvider.Engine(new StubTierProvider(), new StubTierProvider());

        LanguageScore score = engine.Score("qqq zzz", Language.English);

        Assert.Equal(2, score.TokenCount);
        Assert.Equal(0, score.KnownTokenCount);
        Assert.Equal(0, score.Score);
    }

    [Fact]
    public void Tiers_beyond_the_weight_table_use_the_last_weight()
    {
        var engine = StubTierProvider.Engine(
            new StubTierProvider(("rare", 9)),
            new StubTierProvider());

        Assert.Equal(0.3, engine.Score("rare", Language.English).Score, 10);
    }

    [Fact]
    public void Texts_without_tokens_score_empty()
    {
        var engine = StubTierProvider.Engine(new StubTierProvider(("the", 1)), new StubTierProvider());

        LanguageScore score = engine.Score("  ,,  ", Language.English);

        Assert.Equal(LanguageScore.Empty, score);
        Assert.False(score.HasTokens);
    }

    [Fact]
    public void Minimum_tokens_option_drops_very_short_texts()
    {
        var options = new LanguageScoringOptions { MinimumTokens = 2 };
        var engine = StubTierProvider.Engine(
            new StubTierProvider(("the", 1)),
            new StubTierProvider(),
            options);

        Assert.Equal(LanguageScore.Empty, engine.Score("the", Language.English));
        Assert.Equal(2, engine.Score("the world", Language.English).TokenCount);
    }

    [Fact]
    public void Missing_provider_throws()
    {
        var engine = new LanguageScoringEngine(
            new[] { new KeyValuePair<Language, IWordTierProvider>(Language.English, new StubTierProvider()) });

        Assert.Throws<InvalidOperationException>(() => engine.Score("سلام", Language.Persian));
    }

    [Fact]
    public void Weight_for_invalid_tier_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LanguageScoringOptions.Default.WeightFor(0));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    public void Invalid_tier_weight_is_rejected(double weight)
    {
        var options = new LanguageScoringOptions { TierWeights = new[] { weight } };

        Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
    }
}

public sealed class EmbeddedDictionaryScoringTests
{
    private static readonly LanguageScoringEngine Engine = LanguageScoringEngine.ForEmbeddedDictionaries();

    [Fact]
    public void Persian_sentence_scores_high_as_persian()
    {
        LanguageScore score = Engine.Score("سلام خوبی", Language.Persian);

        Assert.Equal(2, score.TokenCount);
        Assert.Equal(2, score.KnownTokenCount);
        Assert.True(score.Score > 0.8, $"Persian score was {score.Score}.");
    }

    [Fact]
    public void English_sentence_scores_high_as_english()
    {
        LanguageScore score = Engine.Score("hello world", Language.English);

        Assert.Equal(2, score.KnownTokenCount);
        Assert.True(score.Score > 0.8, $"English score was {score.Score}.");
    }

    [Fact]
    public void Nonsense_scores_zero_in_both_languages()
    {
        Assert.Equal(0, Engine.Score("zzzqqq xxx", Language.English).Score);
        Assert.Equal(0, Engine.Score("ژژژ ژژژ", Language.Persian).Score);
    }

    [Fact]
    public void Persian_sentence_scores_zero_as_english()
    {
        Assert.Equal(0, Engine.Score("سلام خوبی", Language.English).Score);
    }

    [Fact]
    public void Dictionary_tier_provider_matches_the_dictionary_lookup()
    {
        LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);
        var provider = new DictionaryWordTierProvider(persian);

        Assert.True(persian.TryGetTier("کتاب", out int expected));
        Assert.Equal(expected, provider.GetTier("كتاب")); // Arabic kaf is folded
        Assert.Null(provider.GetTier("zzzqqq"));
        Assert.Same(persian, provider.Dictionary);
    }
}
