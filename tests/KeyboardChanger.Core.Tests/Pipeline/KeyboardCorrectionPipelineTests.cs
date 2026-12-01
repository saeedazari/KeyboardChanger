using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Pipeline;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Core.Tests.Input;
using KeyboardChanger.Core.Tests.Replacement;

namespace KeyboardChanger.Core.Tests.Pipeline;

/// <summary>
/// End-to-end tests of the composition root: fake hook in, fake SendInput out.
/// </summary>
public class KeyboardCorrectionPipelineTests
{
    private const string Typed = "sghl ";
    private const string Replacement = "سلام ";
    private const long Target = 7;

    private static readonly StubTierProvider English = new(("the", 1), ("world", 2));
    private static readonly StubTierProvider Persian = new(("سلام", 1), ("خوبی", 2));

    private static CorrectionPlanner Planner(CorrectionDecisionOptions? options = null) =>
        new(
            new CorrectionAnalyzer(
                new CorrectionDecisionEngine(StubTierProvider.Engine(English, Persian),
                    options ?? new CorrectionDecisionOptions { MinimumTokenCount = 1 })),
            LayoutDirection.EnglishPersianPairs());

    private sealed class Fixture : IDisposable
    {
        private readonly Dictionary<char, int> _scanCodes = new();

        public Fixture(
            FieldSecurity security = FieldSecurity.NotSecure,
            CorrectionDecisionOptions? options = null,
            TextBufferOptions? bufferOptions = null,
            CorrectionPlanner? planner = null)
        {
            Probe.Returns(security, Target);

            Pipeline = new KeyboardCorrectionPipeline(
                Source,
                Map,
                Probe,
                planner ?? Planner(options),
                Injector,
                Targets,
                bufferOptions,
                languageSwitcher: Switcher);

            Pipeline.Start();
        }

        public FakeKeyboardEventSource Source { get; } = new();

        public StubScanCodeCharacterMap Map { get; } = new();

        public StubFieldSecurityProbe Probe { get; } = new();

        public FakeTextInjector Injector { get; } = new();

        public FakeForegroundTargetProvider Targets { get; } = new(Target);

        public RecordingSwitcher Switcher { get; } = new();

        public KeyboardCorrectionPipeline Pipeline { get; }

        /// <summary>Types text as the low-level hook would report it, one scancode per character.</summary>
        public void Type(string text)
        {
            foreach (char character in text)
            {
                Source.RaiseKey(character == ' ' ? VirtualKeys.Space : 0, ScanCodeFor(character), targetId: Target);
            }
        }

        public RawKeyboardEvent SendSpace(bool isKeyDown = true) =>
            Source.RaiseKey(VirtualKeys.Space, ScanCodeFor(' '), isKeyDown, targetId: Target);

        public void TypePhysical(string intended, KeyboardLayout intendedLayout, KeyboardLayout activeLayout)
        {
            foreach (char character in intended)
            {
                Assert.True(intendedLayout.TryGetKey(character, out PhysicalKey key));
                Assert.True(activeLayout.TryGetCharacter(key, out char typed));
                Map.Map(typed, key.Scancode, key.Shifted);
                if (key.Shifted)
                {
                    Source.RaiseKey(VirtualKeys.LeftShift, 42, targetId: Target);
                }

                int virtualKey = key.Scancode == 0x39 ? VirtualKeys.Space : 0;
                Source.RaiseKey(virtualKey, key.Scancode, targetId: Target);
                Source.RaiseKey(virtualKey, key.Scancode, isKeyDown: false, targetId: Target);

                if (key.Shifted)
                {
                    Source.RaiseKey(VirtualKeys.LeftShift, 42, isKeyDown: false, targetId: Target);
                }
            }
        }

        /// <summary>Presses and releases Ctrl+Alt+Z, the default undo gesture.</summary>
        public void PressUndoHotkey(Action? beforeModifiersReleased = null)
        {
            Source.RaiseKey(VirtualKeys.LeftControl, 29, targetId: Target);
            Source.RaiseKey(VirtualKeys.LeftAlt, 56, targetId: Target);
            Source.RaiseKey(0x5A, 44, targetId: Target);
            Source.RaiseKey(0x5A, 44, isKeyDown: false, targetId: Target);
            beforeModifiersReleased?.Invoke();
            Source.RaiseKey(VirtualKeys.LeftAlt, 56, isKeyDown: false, targetId: Target);
            Source.RaiseKey(VirtualKeys.LeftControl, 29, isKeyDown: false, targetId: Target);
        }

        public void Dispose() => Pipeline.Dispose();

        private int ScanCodeFor(char character)
        {
            if (_scanCodes.TryGetValue(character, out int existing))
            {
                return existing;
            }

            int scanCode = 100 + _scanCodes.Count;
            _scanCodes[character] = scanCode;
            Map.Map(character, scanCode);
            return scanCode;
        }
    }

    private sealed class RecordingSwitcher : IInputLanguageSwitcher
    {
        public List<(string Layout, long Target)> Requests { get; } = new();

        public bool TrySwitchTo(string layoutId, long targetId)
        {
            Requests.Add((layoutId, targetId));
            return true;
        }
    }

    private static Fixture Arrange(
        FieldSecurity security = FieldSecurity.NotSecure,
        CorrectionDecisionOptions? options = null) =>
        new(security, options);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_shipped_dictionaries_and_persian_variants_correct_words_in_both_directions(bool useLegacy)
    {
        var planner = CorrectionPlanner.ForEmbeddedWords(() => useLegacy);
        var persian = useLegacy ? KeyboardLayouts.PersianLegacy : KeyboardLayouts.PersianStandard;
        string mistypedPersian = KeyboardLayouts.PersianToEnglish(persian).Convert("خوبی");
        string mistypedEnglish = KeyboardLayouts.EnglishToPersian(persian).Convert("hello");

        var toPersian = planner.PlanCompletedWord(new TextBufferSnapshot("target:7", Target, mistypedPersian + " ", 1, false));
        var toEnglish = planner.PlanCompletedWord(new TextBufferSnapshot("target:7", Target, mistypedEnglish + " ", 2, false));

        Assert.True(toPersian!.ShouldApply);
        Assert.Equal("خوبی ", toPersian.ReplacementText);
        Assert.Equal(persian.Id, toPersian.TargetLayoutId);
        Assert.True(toEnglish!.ShouldApply);
        Assert.Equal("hello ", toEnglish.ReplacementText);
        Assert.Equal(persian.Id, toEnglish.SourceLayoutId);
    }

    [Fact]
    public void Space_corrects_the_wrong_layout_word_and_switches_to_persian()
    {
        using var fixture = Arrange();

        fixture.Type("sghl");
        Assert.True(fixture.SendSpace().Handled);
        Assert.True(fixture.SendSpace(isKeyDown: false).Handled);

        Assert.NotNull(fixture.Pipeline.LastPlan);
        Assert.Equal(Replacement, fixture.Pipeline.LastPlan!.ReplacementText);
        Assert.NotNull(fixture.Pipeline.LastReplacement);
        Assert.True(fixture.Pipeline.LastReplacement!.Applied);
        Assert.Equal(new[] { "backspace:4", "type" }, fixture.Injector.Calls);
        Assert.Equal(new[] { Replacement }, fixture.Injector.TypedTexts);
        Assert.True(fixture.Pipeline.Undo.IsAvailable);
        Assert.Equal(("00050429", Target), Assert.Single(fixture.Switcher.Requests));
    }

    [Fact]
    public void A_word_is_left_alone_until_space()
    {
        using var fixture = Arrange();

        fixture.Type("sghl");

        Assert.Null(fixture.Pipeline.LastPlan);
        Assert.Empty(fixture.Injector.Calls);
        Assert.False(fixture.Pipeline.Undo.IsAvailable);
    }

    [Theory]
    [InlineData("تو", "j,")]
    [InlineData("یک", "d;")]
    [InlineData("چه", "]i")]
    [InlineData("کوچه", ";,]i")]
    [InlineData("نمی‌دانم", "kldBnhkl")]
    public void Real_scancodes_allow_Persian_words_that_look_like_punctuation_in_English(string expected, string typed)
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.TypePhysical(expected + " ", KeyboardLayouts.PersianStandard, KeyboardLayouts.UsEnglish);

        Assert.Equal(expected + " ", Assert.Single(fixture.Injector.TypedTexts));
        Assert.Equal(typed + " ", fixture.Pipeline.LastPlan!.TypedText);
        Assert.Equal(("00050429", Target), Assert.Single(fixture.Switcher.Requests));
    }

    [Theory]
    [InlineData("int j, k; ")]
    [InlineData("var d; ")]
    [InlineData("A, B, C, D; ")]
    [InlineData("choose option j, then continue ")]
    public void Letters_with_punctuation_stay_unchanged_in_English_context(string code)
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.TypePhysical(code, KeyboardLayouts.UsEnglish, KeyboardLayouts.UsEnglish);

        Assert.Empty(fixture.Injector.Calls);
        Assert.Empty(fixture.Switcher.Requests);
    }

    [Fact]
    public void A_second_mistyped_word_can_confirm_a_short_Persian_word_after_English_text()
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.TypePhysical("we are ready ", KeyboardLayouts.UsEnglish, KeyboardLayouts.UsEnglish);
        fixture.TypePhysical("تو ", KeyboardLayouts.PersianStandard, KeyboardLayouts.UsEnglish);
        Assert.Empty(fixture.Injector.Calls);

        fixture.TypePhysical("امروز ", KeyboardLayouts.PersianStandard, KeyboardLayouts.UsEnglish);
        Assert.Equal("تو امروز ", Assert.Single(fixture.Injector.TypedTexts));
    }

    [Theory]
    [InlineData("GOOD ")]
    [InlineData("I am ")]
    [InlineData("git status ")]
    [InlineData("dotnet ")]
    [InlineData("don't ")]
    public void Physical_keys_preserve_case_and_recover_English_short_forms_and_developer_terms(string expected)
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.TypePhysical(expected, KeyboardLayouts.UsEnglish, KeyboardLayouts.PersianStandard);

        Assert.Equal(expected, Assert.Single(fixture.Injector.TypedTexts));
        Assert.Equal(("00000409", Target), Assert.Single(fixture.Switcher.Requests));
    }

    [Fact]
    public void A_failed_automatic_replacement_allows_the_original_space_through()
    {
        using var fixture = Arrange();
        fixture.Injector.Failure = new TextInjectionException("The editor refused the input");
        fixture.Type("sghl");

        Assert.False(fixture.SendSpace().Handled);
        Assert.False(fixture.SendSpace(isKeyDown: false).Handled);
        Assert.Equal(ReplacementOutcome.Failed, fixture.Pipeline.LastReplacement!.Outcome);
        Assert.Empty(fixture.Switcher.Requests);
    }

    [Fact]
    public void Space_checks_only_the_last_word_and_switches_to_english()
    {
        using var fixture = Arrange();
        fixture.Type("سلام  صخقمی ");

        Assert.Equal("صخقمی ", fixture.Pipeline.LastPlan!.TypedText);
        Assert.Equal("world ", Assert.Single(fixture.Injector.TypedTexts));
        Assert.Equal(new[] { "backspace:5", "type" }, fixture.Injector.Calls);
        Assert.Equal(("00000409", Target), Assert.Single(fixture.Switcher.Requests));
    }

    [Fact]
    public void Punctuation_inside_mistyped_word_is_checked_and_repeated_spaces_do_not_reapply_it()
    {
        using var fixture = Arrange();
        fixture.Type("the o,fd   ");

        Assert.Equal("خوبی ", Assert.Single(fixture.Injector.TypedTexts));
        Assert.Single(fixture.Switcher.Requests);
    }

    [Theory]
    [InlineData("the world سلام خوبی ")]
    [InlineData("sghl123 sghl.local sgسلامhl ")]
    public void Recognized_words_and_uncertain_tokens_are_left_alone(string text)
    {
        using var fixture = Arrange();
        fixture.Type(text);

        Assert.Empty(fixture.Injector.Calls);
        Assert.Empty(fixture.Switcher.Requests);
    }

    [Fact]
    public void An_overflowed_word_is_not_mistaken_for_a_complete_word()
    {
        using var fixture = new Fixture(bufferOptions: new TextBufferOptions { MaxCharacters = 5 });
        fixture.Type("xxsghl ");
        Assert.Empty(fixture.Injector.Calls);

        using var nextWord = new Fixture(bufferOptions: new TextBufferOptions { MaxCharacters = 6 });
        nextWord.Type("xxsghl sghl ");
        Assert.Equal(Replacement, Assert.Single(nextWord.Injector.TypedTexts));
    }

    [Fact]
    public void A_field_probe_can_recover_without_using_the_untracked_prefix()
    {
        using var fixture = Arrange(FieldSecurity.Unknown);
        fixture.Type("x");
        fixture.Probe.Returns(FieldSecurity.NotSecure, Target);
        fixture.Type("sghl ");
        Assert.Empty(fixture.Injector.Calls);

        fixture.Type(Typed);
        Assert.Equal(Replacement, Assert.Single(fixture.Injector.TypedTexts));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_ambiguous_word_is_suggested_and_the_next_word_can_confirm_the_correction(bool useLegacy)
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => useLegacy));
        var persian = useLegacy ? KeyboardLayouts.PersianLegacy : KeyboardLayouts.PersianStandard;
        var mistypedEnglish = KeyboardLayouts.EnglishToPersian(persian);

        fixture.Type(mistypedEnglish.Convert("how "));
        Assert.Equal("how ", fixture.Pipeline.LastPlan!.ReplacementText);
        Assert.False(fixture.Pipeline.LastPlan.ShouldApply);
        Assert.Empty(fixture.Injector.Calls);

        fixture.Type(mistypedEnglish.Convert("are "));
        Assert.Equal("how are ", Assert.Single(fixture.Injector.TypedTexts));
        Assert.Equal(("00000409", Target), Assert.Single(fixture.Switcher.Requests));

        fixture.Type("you today ");
        Assert.Single(fixture.Injector.TypedTexts);
    }

    [Theory]
    [InlineData("این روش اخص کاربرد دارد ")]
    [InlineData("select * from users where id = 42 ")]
    [InlineData("سلام سعید امروز هوا چطوره ")]
    [InlineData("hello world how are you today ")]
    public void Correct_sentences_are_left_unchanged_with_the_shipped_dictionaries(string text)
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.Type(text);

        Assert.Empty(fixture.Injector.Calls);
        Assert.Empty(fixture.Switcher.Requests);
    }

    [Fact]
    public void A_short_recognized_sql_identifier_does_not_raise_a_suggestion()
    {
        using var fixture = new Fixture(planner: CorrectionPlanner.ForEmbeddedWords(() => false));
        fixture.Type("select name from users where id ");

        Assert.Null(fixture.Pipeline.LastPlan);
        Assert.Empty(fixture.Injector.Calls);
    }

    [Fact]
    public void The_undo_hotkey_puts_the_typed_text_back()
    {
        using var fixture = Arrange();
        fixture.Type(Typed);

        fixture.PressUndoHotkey(() => Assert.Single(fixture.Injector.TypedTexts));

        Assert.NotNull(fixture.Pipeline.LastUndo);
        Assert.True(fixture.Pipeline.LastUndo!.Succeeded);
        Assert.Equal(Typed, fixture.Pipeline.LastUndo.Entry!.OriginalText);
        Assert.Equal(
            new[] { "backspace:4", "type", "backspace:5", "type" },
            fixture.Injector.Calls);
        Assert.Equal(new[] { Replacement, Typed }, fixture.Injector.TypedTexts);
        Assert.False(fixture.Pipeline.Undo.IsAvailable);
        Assert.Equal(new[] { ("00050429", Target), ("00000409", Target) }, fixture.Switcher.Requests);
    }

    [Fact]
    public void The_undo_hotkey_is_ignored_without_a_replacement()
    {
        using var fixture = Arrange();

        fixture.PressUndoHotkey();

        Assert.NotNull(fixture.Pipeline.LastUndo);
        Assert.Equal(UndoOutcome.NothingToUndo, fixture.Pipeline.LastUndo!.Outcome);
        Assert.Empty(fixture.Injector.Calls);
    }

    [Fact]
    public void A_medium_confidence_plan_is_only_a_suggestion()
    {
        var options = new CorrectionDecisionOptions
        {
            MinimumTokenCount = 1,
            HighConfidenceMinimumScore = 0.95,
            MediumConfidenceDelta = 0.10,
            MediumConfidenceMinimumScore = 0.30,
        };

        using var fixture = Arrange(options: options);

        fixture.Type("o,fd");
        Assert.False(fixture.SendSpace().Handled);
        Assert.False(fixture.SendSpace(isKeyDown: false).Handled);

        Assert.NotNull(fixture.Pipeline.LastPlan);
        Assert.False(fixture.Pipeline.LastPlan!.ShouldApply);
        Assert.Null(fixture.Pipeline.LastReplacement);
        Assert.Empty(fixture.Injector.Calls);
        Assert.False(fixture.Pipeline.Undo.IsAvailable);
    }

    [Fact]
    public void A_medium_confidence_plan_is_offered_and_can_be_applied_on_request()
    {
        var options = new CorrectionDecisionOptions
        {
            MinimumTokenCount = 1,
            HighConfidenceMinimumScore = 0.95,
            MediumConfidenceDelta = 0.10,
            MediumConfidenceMinimumScore = 0.30,
        };

        using var fixture = Arrange(options: options);
        CorrectionPlan? suggested = null;
        fixture.Pipeline.SuggestionAvailable += (_, plan) => suggested = plan;

        fixture.Type("o,fd ");

        Assert.NotNull(suggested);
        Assert.False(suggested!.ShouldApply);
        Assert.Equal("خوبی ", suggested.ReplacementText);
        Assert.Empty(fixture.Injector.Calls);

        ReplacementResult result = fixture.Pipeline.ApplySuggestion(suggested);

        Assert.True(result.Applied);
        Assert.Equal(new[] { "backspace:5", "type" }, fixture.Injector.Calls);
        Assert.Equal(new[] { "خوبی " }, fixture.Injector.TypedTexts);
        Assert.True(fixture.Pipeline.Undo.IsAvailable);

        fixture.PressUndoHotkey();

        Assert.True(fixture.Pipeline.LastUndo!.Succeeded);
        Assert.Equal(new[] { "خوبی ", "o,fd " }, fixture.Injector.TypedTexts);
    }

    [Fact]
    public void A_password_field_is_never_replaced()
    {
        using var fixture = Arrange(FieldSecurity.Secure);

        fixture.Type(Typed);
        fixture.PressUndoHotkey();

        Assert.Null(fixture.Pipeline.LastPlan);
        Assert.Null(fixture.Pipeline.LastReplacement);
        Assert.Empty(fixture.Injector.Calls);
    }

    [Fact]
    public void Disposing_the_pipeline_detaches_from_the_source()
    {
        var fixture = Arrange();
        fixture.Type(Typed);
        fixture.Injector.Calls.Clear();
        fixture.Injector.TypedTexts.Clear();

        fixture.Dispose();

        fixture.Source.RaiseKey(VirtualKeys.LeftControl, 29, targetId: Target);
        fixture.Source.RaiseKey(VirtualKeys.LeftAlt, 56, targetId: Target);
        fixture.Source.RaiseKey(0x5A, 44, targetId: Target);

        Assert.Empty(fixture.Injector.Calls);
    }
}
