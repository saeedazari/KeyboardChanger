# KeyboardChanger

A lightweight, fully offline Windows tray application that notices when Persian
text was typed with the English keyboard layout (or English text with the Persian
layout) and corrects it by **physical key position**, never by guessing meanings
and never with cloud services or language models.

- **No network access at runtime. No telemetry. No AI.** All data ships locally.
- **Conservative:** correcting only when the converted phrase is demonstrably
  more plausible; uncertainty means "do nothing".
- **Layout mapping, not transliteration:** every character is mapped through its
  real Windows scancode, so `پ چ ژ گ ک ی` → `m ] C ' ; d`.

## Use

Add **English (United States)** and **Persian** or **Persian (Standard)** as
Windows input keyboards. Launch KeyboardChanger and leave **Switch the keyboard
layout after a correction** enabled in the tray settings.

Each Space checks the word immediately before it. For example, type `sghl` in
US English and press Space to get `سلام ` and continue in Persian. In the Persian
layout, type the physical keys for `hello` (displayed as `اثممخ`) and press Space
to get `hello ` and continue in English. Earlier words and their spacing are
preserved. If the original is also a dictionary word, such as `اخص` for
`how`, the app offers the alternative. A clearly mistyped next word in the
same direction can confirm both words, for example when typing `how are`.
Press and release **Ctrl+Alt+Z** immediately after a correction to undo it and
restore the earlier layout.

## Status

| Phase | Scope | State |
| --- | --- | --- |
| 1 | Keyboard-layout conversion engine + exhaustive unit tests | **Implemented and tested** |
| 2 | Offline Persian/English dictionaries | **Implemented and tested** |
| 3 | Deterministic scoring and correction decisions | **Implemented and tested** |
| 4 | Global keyboard monitoring and text buffer | **Implemented and tested** |
| 5 | Safe replacement and undo | **Implemented and tested** |
| 6 | WPF dashboard, tray, notifications | **Implemented and tested** |
| 7 | Integration and system testing | **Automated part verified** — published build, tray, dashboard render, single instance and idle cost; the interactive typing matrix still needs a human, see [`docs/manual-test-log.md`](docs/manual-test-log.md) |
| 8 | Installer / standalone build | **Implemented and verified** — single-file publish plus an Inno Setup installer, with a real install/run/uninstall cycle |

This repository contains the solution, the conversion library, the offline
dictionaries, the deterministic scoring/correction engine, the Windows input
adapters, the correction pipeline and the WPF tray application, with their test
suites, plus a self-contained publish and an installer. The published build was
started on a real desktop, its dashboard opened, its single-instance guard and
its install/uninstall cycle were verified; an actual correction has **not** been
applied to a real text field yet, because the hook ignores injected input and no
automation can therefore type at it. See
[`docs/manual-test-log.md`](docs/manual-test-log.md) for the exact list of what
was and was not exercised.

## Why the specification's example differs from this converter

The specification shows:

```
input:  slh khoobi
output: سلام خوبی
```

That pair is **phonetic transliteration** (`s`→س, `l`→ل, `h`→ا), not the
Windows Persian keyboard. On the real Persian layout:

- `s` is **س**, `l` is **م**, `h` is **ا** — so `slh` types **سما**;
- `سلام` is typed `s g h l`; `خوبی` is typed `o , f d`.

The physical conversion verified by the tests is therefore:

```
"سلام خوبی"  <->  "sghl o,fd"
```

The project follows the specification's explicit requirement to use real key
positions rather than a transliteration table. A phonetic mode is deliberately
not included, because it would be the "simplistic transliteration algorithm"
the specification forbids and would corrupt correct English words.

## Architecture

```
KeyboardChanger.sln
├─ src/KeyboardChanger.Core           net8.0, no third-party dependencies
│  ├─ Layouts/                        Phase 1 (done)
│  │  ├─ PhysicalKey                  scancode + shift state identity
│  │  ├─ KeyboardLayout(Entry)        immutable bidirectional key/char model
│  │  ├─ KeyboardLayoutXmlLoader      parses the Windows layout tables
│  │  ├─ KeyboardLayouts              US English, Persian (Standard), Persian
│  │  ├─ KeyboardLayoutConverter      key-position conversion + statistics
│  │  └─ ConversionResult             text + mapped/changed/preserved counts
│  ├─ Dictionaries/                   Phase 2 (done)
│  │  ├─ Language                     English, Persian
│  │  ├─ DictionaryWordNormalizer     folding shared by builder and runtime
│  │  ├─ LanguageDictionary           immutable word set with frequency tiers
│  │  └─ LanguageDictionaryLoader     embedded resources + tolerant parser
│  ├─ Scoring/                        Phase 3 (done)
│  │  ├─ WordTokenizer                language-aware word tokens, folded like the dictionaries
│  │  ├─ IWordTierProvider            tier lookup abstraction
│  │  ├─ DictionaryWordTierProvider    adapter over LanguageDictionary
│  │  ├─ LanguageScoringOptions        tier weights, minimum token count
│  │  └─ LanguageScoringEngine         weighted known-word plausibility score
│  ├─ Correction/                     Phase 3 (done)
│  │  ├─ CorrectionCandidate           converted text + target language + layout pair
│  │  ├─ CorrectionConfidence          None / Medium / High
│  │  ├─ CorrectionDecisionOptions     configurable thresholds
│  │  ├─ CorrectionDecisionEngine      directional score comparison → confidence
│  │  └─ CorrectionAnalyzer            converter + decision engine for one layout pair
│  ├─ Text/PersianTextNormalizer      Arabic variant → Persian code points
│  ├─ Input/                          Phase 4 (done)
│     ├─ KeyboardModifiers            modifier flags, including Caps Lock
│     ├─ ModifierTracker              modifier state derived from raw key events
│     ├─ RawKeyboardEvent             scancode, direction, injected flag, target
│     ├─ IKeyboardEventSource         key event + boundary (focus/click) abstraction
│     ├─ IScanCodeCharacterMap        physical key → character
│     ├─ KeyboardLayoutScanCodeMap    wired to the Phase 1 layout tables
│     ├─ DelegateScanCodeMap          adapter for custom lookups
│     ├─ IFieldSecurityProbe          "is this a password field?" abstraction
│     ├─ TextBufferManager/Channel    rolling per-target buffer + version token
│     ├─ KeyboardMonitor              raw events → buffer edits, conservative resets
│     ├─ KeyboardShortcut             configurable gesture (Ctrl+Alt+Z by default)
│     ├─ IForegroundTargetProvider    foreground window identity for re-checks
│     └─ NonBlockingFieldProbe        cached, off-thread field probe decorator
│  ├─ Replacement/                    Phase 5 (done)
│  │  ├─ LayoutDirection              one source → target layout pair to try
│  │  ├─ CorrectionPlanner            snapshot → at most one correction plan
│  │  ├─ CorrectionPlan               phrase + replacement + buffer identity
│  │  ├─ ITextInjector                delete/type abstraction (no clipboard)
│  │  ├─ IInputLanguageSwitcher       "make the window type this layout next" abstraction
│  │  ├─ ReplacementService           re-checks target/field/version, then injects
│  │  ├─ UndoService                  single-step undo on a configurable hotkey
│  │  └─ Replacement/Undo results     outcome enums with the reason kept
│  └─ Pipeline/                       Phase 4–5 composition
│     └─ KeyboardCorrectionPipeline   monitor + planner + replacement + undo, testable end to end
├─ src/KeyboardChanger.Windows        net8.0-windows, Phases 4–5 (done)
│  ├─ Win32/NativeMethods             hook, foreground, edit-control and SendInput interop
│  ├─ Input/LowLevelKeyboardHook      WH_KEYBOARD_LL on scancodes
│  ├─ Input/ForegroundAndClickWatcher EVENT_SYSTEM_FOREGROUND + WH_MOUSE_LL
│  ├─ Input/WindowsKeyboardEventSource composed IKeyboardEventSource
│  ├─ Input/PasswordFieldProbes       UIA IsPassword + EM_GETPASSWORDCHAR
│  ├─ Input/ForegroundTargetProvider  GetForegroundWindow as the event target id
│  ├─ Input/WindowsScanCodeCharacterMap  active input layout → shipped layout table
│  └─ Input/SendInputTextInjector     SendInput with KEYEVENTF_UNICODE, no clipboard
├─ src/KeyboardChanger.Desktop        net8.0-windows WPF, Phase 6 (done)
│  ├─ App.xaml(.cs)                   tray-only startup, single-instance guard and resources
│  ├─ Assets/KeyboardChanger.ico      exe icon + embedded tray icon (tools/make-icon.ps1)
│  ├─ Startup/SingleInstanceGuard     per-session mutex + activation event
│  ├─ AppHost                         real adapters → pipeline; enable, save, accept suggestion
│  ├─ Settings/AppSettings            preferences model with range clamping
│  ├─ Settings/SettingsManager        tolerant JSON in %APPDATA%\KeyboardChanger
│  ├─ Settings/AutoStartManager       per-user Run key
│  ├─ Tray/TrayIconController         NotifyIcon, menu, warnings
│  ├─ Views/MainWindow                dashboard: state, toggles, counters, last correction
│  ├─ Views/SuggestionWindow          non-activating Apply/Ignore popup
│  └─ Views/PopupWindowStyles         WS_EX_NOACTIVATE for the popup
├─ installer/KeyboardChanger.iss      per-user Inno Setup installer
├─ resources/keyboard-layouts/        authoritative KBD*.DLL tables + provenance
├─ resources/dictionaries/            normalised word lists + LICENSES.md
├─ tools/DictionaryBuilder/           raw sources → tiered, sorted word lists
├─ tools/fetch-keyboard-layouts.sh    reproducible refresh of those tables
├─ tools/fetch-dictionaries.sh        hash-verified dictionary downloads
├─ tools/make-icon.ps1                regenerates the .ico from code
├─ tools/smoke-run.ps1                published-build smoke test
├─ tools/verify-installer.ps1         install/run/uninstall acceptance test
├─ tests/KeyboardChanger.Core.Tests   xUnit, 406 tests (engine + pipeline)
└─ tests/KeyboardChanger.Desktop.Tests xUnit, 5 tests (settings storage, XAML smoke)
```

The application will add these modules around the core (phase names in
parentheses). They are separate projects/classes so that all decision logic can
be unit tested without a keyboard:

1. **KeyboardMonitor** — done (4): `WH_KEYBOARD_LL` on scancodes, modifier state,
   injected input ignored, buffer scoped to the foreground window.
2. **TextBufferManager** — done (4): rolling buffer, backspace handling,
   invalidation on cursor movement, clicks, focus/window changes and shortcuts,
   password-field exclusion with an "unknown means secure" rule.
3. **KeyboardLayoutConverter** — done (1).
4. **LanguageDictionary** — done (2).
5. **LanguageScoringEngine** — deterministic plausibility score (3, done).
6. **CorrectionDecisionEngine** — high / medium / low confidence decisions (3, done).
7. **TextReplacementService** — done (5): `SendInput`-based Unicode replacement
   with re-verification and a single-step undo on `Ctrl+Alt+Z`.
8. **SuggestionWindow** — done (6): non-activating Apply/Ignore popup with auto-hide.
9. **SettingsManager** — done (6): JSON settings in `%APPDATA%\KeyboardChanger`.
10. **MainWindow + TrayIconController** — done (6): WPF dashboard and tray shell.

## Using the Phase 1 engine

```csharp
using KeyboardChanger.Core.Layouts;

var toPersian = KeyboardLayouts.EnglishToPersian();   // US -> Persian (Standard)
string persian = toPersian.Convert("sghl o,fd");      // "سلام خوبی"

var toEnglish = KeyboardLayouts.PersianToEnglish();
string english = toEnglish.Convert("سلام خوبی");       // "sghl o,fd"

// Statistics for the scoring engine:
var result = toPersian.ConvertDetailed("sghl 123");
// result.Text                 = "سلام ۱۲۳"
// result.MappedCharacterCount = 8
// result.ChangedCharacterCount= 8
// result.PreservedCharacters  = empty
```

`KeyboardLayoutConverter` never throws on unknown characters: anything the
source layout cannot produce (emoji, CJK, Cyrillic, `€`) is preserved and
counted. Conversion is always one UTF-16 code unit per code unit, so nothing can
be lost or duplicated.

## Using the Phase 2 dictionaries

```csharp
using KeyboardChanger.Core.Dictionaries;

LanguageDictionary english = LanguageDictionaryLoader.Get(Language.English);
english.Contains("Hello");                     // true, lookup is case-insensitive
english.TryGetTier("the", out int tier);       // true, tier 1 (most common)

LanguageDictionary persian = LanguageDictionaryLoader.Get(Language.Persian);
persian.Contains("كتاب");                      // true, Arabic kaf folded to ک
persian.Contains("می‌خواهم");                   // true, ZWNJ folded away
```

The dictionaries are embedded in `KeyboardChanger.Core`, so loading them touches
no files and no network. `Count`, `MaximumTier` and `EnumerateWords()` are the
whole surface the scoring engine needs.

## Using the Phase 3 scoring engine

```csharp
using KeyboardChanger.Core.Correction;
using KeyboardChanger.Core.Dictionaries;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Scoring;

// 1. Score one text in one language (0..1).
LanguageScoringEngine scoring = LanguageScoringEngine.ForEmbeddedDictionaries();
scoring.Score("سلام خوبی", Language.Persian);  // TokenCount 2, KnownTokenCount 2, Score 1.0
scoring.Score("sghl o,fd", Language.English);  // "sghl" unknown, "fd" tier 7 -> Score 0.15

// 2. Decide about the physical conversion of a typed phrase.
var engine = new CorrectionDecisionEngine(scoring);
var analyzer = new CorrectionAnalyzer(engine);

CorrectionDecision decision = analyzer.Analyze(
    "sghl o,fd",
    KeyboardLayouts.UsEnglish,
    KeyboardLayouts.PersianStandard,
    Language.English,   // what the user probably meant to type
    Language.Persian);  // what the layout pair produces

decision.Confidence;                             // High, decision.ShouldApply == true
decision.Candidate!.ConvertedText;               // "سلام خوبی"
```

- `Confidence` is `High` (apply), `Medium` (offer as a suggestion) or `None`
  (leave the text untouched); `ShouldApply` / `ShouldSuggest` wrap that.
- `Delta` is `score(converted) − score(original)`: the conversion must read
  better than what was typed, otherwise nothing happens.
- `Candidate` / `SuggestedText` are `null` for `None`, so a caller cannot apply
  an uncertain correction by accident.
- The original text is always scored in the language it was typed in and the
  converted text in the language the layout pair claims, which is why the two
  scores are comparable.

### Scoring rules (all deterministic, all local)

- **Tokens:** maximal runs of the target language's letters, folded with the same
  `DictionaryWordNormalizer` the dictionaries were built with. Punctuation,
  whitespace, digits and the other script split tokens; runs the normalizer
  rejects (single letters, digit-only runs) are not tokens at all.
- **Score:** `Σ tierWeight(known token) / token count`. Tier 1 = `1.0`, then
  `0.8, 0.6, 0.5, 0.4, 0.35, 0.3`; unknown tokens contribute `0` but stay in the
  denominator. No context, no grammar inferences, no model.
- **Decision:** `High` needs `delta ≥ 0.18` **and** a converted score `≥ 0.50`;
  `Medium` needs `delta ≥ 0.10` and `≥ 0.30`; both sides need at least 2 word
  tokens. Every threshold is settable on `CorrectionDecisionOptions` and invalid
  combinations (medium above high, scores outside `[0, 1]`, fewer than 1 token)
  throw instead of silently misbehaving.
- **No-op guard:** if the layout pair does not change the text at all, no
  candidate is produced.

### Behaviour details

- **Layouts:** US English (`KBDUS.DLL`), Persian (Standard) (`KBDFAR.DLL`) and
  the legacy Persian (`KBDFA.DLL`). The standard layout is the default.
  Persian Standard places `پ` on `M` and types Persian digits; the legacy layout
  places `پ` on `\` and types ASCII digits. Both are shipped and selectable.
- **Digits and punctuation:** whatever the Persian key physically produces is
  the result — `?`→`؟`, `[`→`ج`, `;`→`ک`, `,`→`و`, `` ` ``→ZWNJ/ZWJ depending on
  the layout.
- **Symbols are never dropped:** a character without a key in the source layout
  is copied through unchanged, so `* / - + .` typed with the phrase appear in the
  replacement exactly as typed. The one thing that used to corrupt them was Caps
  Lock: it must invert only letters. Inverting every key turned `*` into `8`,
  `-` into `_` and `/` into `?`, which made the replacement delete the symbols the
  user had typed. `KeyboardLayoutScanCodeMap` now inverts Caps Lock for keys whose
  two shift states are the same letter in different case, and only those.
- **Uppercase:** Persian has no letter case, so `EnglishToPersian()` maps `A-Z`
  to the same key as `a-z` (a sentence starting with `Sghl` still becomes
  `سلام`). Set `TreatLatinUppercaseAsLowercase = false` for strict physical
  behaviour (`SGH` → `ئأآ`).
- **Arabic variants:** `PersianToEnglish()` normalizes `ك`, `ي`, `ى` and
  Arabic-Indic digits first, so copied Arabic-flavoured text is understood.
- **Excluded keys:** Ctrl/Alt/AltGr results, numpad keys and multi-character
  ligatures (the Iranian rial sign on `Shift+4`/`Shift+R`) have no single
  character result and are not mapped. Layout tables are embedded at build time;
  the runtime needs no files or network.

## Keyboard data provenance

`resources/keyboard-layouts/` contains the XML key tables exported by
[kbdlayout.info](https://kbdlayout.info) from `KBDUS.DLL`, `KBDFAR.DLL` and
`KBDFA.DLL` (version 10.0.29667.1000), downloaded 2026-11-21. See
`resources/keyboard-layouts/SOURCE.md` for URLs, licensing notes and the exact
import rules, and re-run `tools/fetch-keyboard-layouts.sh` to refresh them.
Every main-block key of every layout is asserted in
`KeyboardLayoutDataTests.cs`, so an accidental table edit cannot pass unnoticed.

## Build and test

Requires the .NET 8 SDK or newer (the repository is built with the .NET 10 SDK
and targets `net8.0`).

```bash
dotnet build KeyboardChanger.sln -c Release
dotnet test KeyboardChanger.sln
```

The Phase 1 suite covers all 48 main keys × 2 shift states × 3 layouts,
uppercase/lowercase, digits, punctuation, Persian-specific letters, Arabic
variants, unmapped Unicode, mixed scripts, statistics, stability/round-trip
properties and documented edge cases. The Phase 2 suite checks that both
embedded dictionaries load, are large and ordinally sorted, contain common words
and reject nonsense, and that every stored word satisfies the normalisation
rules; it also covers parser rejects, duplicate tiers and the folding rules. The
Phase 3 suite pins the tokenizer, the tier-weighted score (including unknown
tokens, tier overflow and empty texts), every threshold boundary, the no-change
cases and both real layout directions against the embedded dictionaries. The
Phase 4 suite drives the monitor through a fake event source, a stub scancode map
and a stub field probe: modifier tracking, buffer capacity/backspace/versioning,
resets on caret keys, clicks and target switches, injected keys ignored,
shortcut handling, the password-field lock and the live mapping from scancodes to
real characters in the embedded US and Persian tables. No test touches a real
keyboard or window.

The Phase 5 suite pins shortcut matching, plan selection and the medium-only
suggestion case, every refusal path of the replacement service (stale version,
changed foreground window, secure field, delete limit, injection failure), the
undo paths (restore, refusal after more typing, refusal after a window change,
hotkey handling including injected and key-up events) and the cached, off-thread
field probe with a controllable clock. The pipeline suite runs the whole flow
through fake input and a recording injector: typing `sghl` and pressing Space
replaces the word once, `Ctrl+Alt+Z` puts the typed text back, a medium plan only raises a suggestion and
is applied only after the user accepts it, and a password field is never touched.

The Phase 6 tests cover settings storage: defaults without a file, a full round
trip, a corrupt file falling back to defaults with a warning, range clamping, and
an STA smoke test that loads the real windows and application resources.

## Publish and install

```bash
# Self-contained single file (~172 MB; WPF cannot be trimmed).
dotnet publish src/KeyboardChanger.Desktop/KeyboardChanger.Desktop.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -p:PublishReadyToRun=true \
  -o artifacts/publish/win-x64

# Installer (~49 MB, per-user, no UAC) — needs Inno Setup 6.3+ or 7.
iscc installer\KeyboardChanger.iss
```

- The installer is written by `installer/KeyboardChanger.iss`; it installs to
  `%LOCALAPPDATA%\Programs\KeyboardChanger`, creates a Start Menu shortcut and an
  optional desktop shortcut, and needs no elevation because the hook and
  `SendInput` run as the logged-on user.
- **Start with Windows is never installed by the installer.** The in-app setting
  (the per-user `Run` key) stays the only source of truth; the uninstaller does
  remove a leftover `Run` value, and asks before deleting
  `%APPDATA%\KeyboardChanger` (kept by default, and kept silently).
- Metadata lives in `KeyboardChanger.Desktop.csproj` (`Version`, `Product`,
  `Company`, `Copyright`) and is mirrored by `#define MyAppVersion` in the `.iss`;
  keep the two in step.
- The icon is `src/KeyboardChanger.Desktop/Assets/KeyboardChanger.ico`, generated
  by `tools/make-icon.ps1` (16/24/32/48/64/128 DIB frames plus a 256 px PNG
  frame). It is both the executable icon and the embedded tray icon.
- `app.manifest` requests `asInvoker` and no elevation; it deliberately has no DPI
  block because WPF on .NET 8 declares per-monitor-v2 itself.

Verification helpers (both drive real processes, not mocks):

```bash
powershell -File tools/smoke-run.ps1          # published exe from an empty folder + second launch
powershell -File tools/verify-installer.ps1   # silent install, run, uninstall
```

## Roadmap detail

### Phase 2 — offline dictionaries (done)

- **English:** [SCOWL](https://wordlist.aspell.net/) 2020.12.07 (MIT-like
  licence, copyright notice reproduced in
  `resources/dictionaries/licenses/`), bands 10–60 including proper names,
  abbreviations and contractions. The band a word appears in is its tier
  (1 = most common). 79,139 words.
- **Persian:** `samanvp/persian-lexicon` (MIT, 2022 Saman Vaisipour) and
  `jadijadi/persianwords` (CC0-1.0), pinned to specific commits. 72,397 words
  in three tiers: common words + stop words, corpus lexicon, internet words.
- Every source is pinned by commit/tarball URL **and** SHA-256;
  `tools/fetch-dictionaries.sh` verifies both before use. The raw downloads are
  git-ignored; `tools/DictionaryBuilder` produces the committed
  `resources/dictionaries/english.txt` and `persian.txt`.
- Format is `word<TAB>tier`, UTF-8 without BOM, ordinal-sorted, so the output is
  byte-for-byte reproducible. `DictionaryWordNormalizer` folds case, Arabic
  variants and ZWNJ with exactly the same code the runtime uses for lookups.
- Nothing is hand-written: `resources/dictionaries/LICENSES.md` records every
  source, version, licence, hash and the normalisation/filtering rules, and the
  builder prints how many source lines it skipped.
- No hardcoded "example dictionaries"; unknown names, technical terms,
  abbreviations and identifiers are treated as neutral tokens, not errors.

### Phase 3 — deterministic scoring (done)

`WordTokenizer` produces the exact normalised forms the dictionaries store, so
`می‌خواهم` and `میخواهم`, `كتاب` and `کتاب`, `Hello` and `hello` are one token.
`LanguageScoringEngine` scores a text as the tier-weighted fraction of known
words, with unknown words diluting the score; missing dictionaries throw rather
than silently scoring zero.

`CorrectionDecisionEngine` compares the typed text in the language it was typed
in with the converted text in the language the layout pair claims, and maps the
advantage to `High`, `Medium` or `None` using configurable deltas, absolute score
floors and the minimum two-word rule. `None` is the default for every ambiguous
case, a conversion that does not beat the original is rejected even when it
looks like words, and no candidate is built when the layout pair leaves the text
unchanged. Both directions of the real English/Persian pair are covered by tests
(`"sghl o,fd"` → `"سلام خوبی"` is applied; correct text in either language is
left alone).

The score deliberately has no script-coherence, punctuation or short-word
heuristics: they are unverifiable guesses, and the wording of this roadmap is
superseded by the behaviour described above and pinned by the tests.

### Phase 4 — global monitoring (done)

`WH_KEYBOARD_LL` reports the scancode, the key direction, the `LLKHF_INJECTED`
(and lower-integrity) flags and the foreground window. Modifiers are tracked from
the events themselves instead of `GetKeyboardState`, and Caps Lock inverts Shift
exactly as Windows does. Events our own correction step will inject are dropped,
so the buffer can never feed itself.

The buffer is per target window: switching the foreground window, moving focus
or clicking starts a fresh channel, and Delete, arrow keys, Home/End/Page, Tab, Enter, Escape and any
Ctrl/Alt/Win shortcut clear it, because the caret position is then unknowable.
Every mutation bumps a version token, and
`TextBufferChannel.IsCurrent(snapshot)` lets Phase 5 drop results computed for a
buffer that has moved on.

Password fields are excluded by UI Automation's `IsPassword` and the
`EM_GETPASSWORDCHAR` fallback. When neither can decide, the field is treated as a
password field and left alone (configurable through
`TextBufferOptions.TreatUnknownFieldsAsSecure`), which is the safe side of "do not
touch when unsure".

UI Automation runs off the keyboard-hook thread. When focus changes, the
previous field's cached answer is discarded. If typing starts before the new
field is confirmed, the incomplete word is skipped.

### Phase 5 — replacement and undo (done)

`CorrectionPlanner` tries both directions of the English/Persian pair and keeps
the most convincing decision when Space completes a word. The desktop uses a
one-word minimum and requires the conversion to form a whole word. A plan records
the buffer identity, its version, and the exact suffix including the triggering
space.

`ReplacementService` applies nothing until it has re-checked four things: the
plan is high confidence, the target window is still the foreground window, the
field is not secure, and the channel id and buffer version still match. Only
then does it backspace the tracked suffix and retype the conversion in one
`SendInput` batch with `KEYEVENTF_UNICODE` — no clipboard, no virtual-key translation,
no dependence on the active layout. Those events carry the injected flag, so the
monitor drops them instead of buffering our own output. A configurable limit
(`MaximumCharactersToDelete`, 512) refuses absurd plans, and any injection
failure clears the buffer and is reported with its reason.

The replacement text is in the target language, so the window's input language
follows it immediately: `IInputLanguageSwitcher` (implemented by
`WindowsInputLanguageSwitcher` as `LoadKeyboardLayout` +
`WM_INPUTLANGCHANGEREQUEST` to the focused control) switches the corrected window
to the layout the plan converted to, which is what keeps the rest of the sentence
from being typed in the wrong layout. Only that window changes; the system
default and other applications keep their layout. A refused switch (the variant
is not installed, the app ignores the message) never undoes the replacement, and
the switch can be turned off in the dashboard.

`UndoService` keeps one step, exposed on `Ctrl+Alt+Z` (configurable). Undo
refuses when the foreground window changed or when text was typed after the
replacement, because backspacing the replacement length would then delete the
wrong characters. The undo keystrokes are injected too, so they are ignored by
the monitor. Undo also switches the layout back to the one the text was typed
with, so the restored text and the active layout agree again.

`NonBlockingFieldProbe` fixes the Phase 4 limitation: the hook thread now gets
the cached field answer immediately and UI Automation runs behind it on a
task, refreshed after a configurable interval (2 s) and invalidated explicitly
on focus changes. A first look at a target answers `Unknown`, which the monitor
still treats as a password field.

The planner and both services are pure .NET and covered by deterministic tests
with a recording injector, a fake foreground provider and the real layout tables;
the `SendInput` injector itself has no automated test and was not exercised on a
real desktop.

### Phase 6 — desktop shell (done)

`KeyboardChanger.Desktop` is a tray-only WPF application that wires the pipeline to
the real Windows adapters and everything the user needs to control it.

- **Tray** (`TrayIconController`): enable/pause, open the dashboard, open the
  settings folder, exit. The tooltip shows the state and the correction count; a
  failed hook install is reported as a tray warning instead of a crash.
- **Dashboard** (`MainWindow`): state pill, the enable toggle (applied and saved
  immediately), the suggestion toggle, the typed-layout choice, the
  "leave unidentified fields untouched" toggle, start-with-Windows, the two
  counters and the last correction. Closing the window only hides it.
- **Suggestion popup** (`SuggestionWindow`): for medium-confidence plans only. It
  is created with `WS_EX_NOACTIVATE` and never activates, so clicking Apply does
  not move the foreground window and the accepted plan still passes the
  replacement service's target and buffer checks. It auto-hides after a
  configurable timeout, and `Ctrl+Alt+Z` still undoes what it applied.
- **Settings** (`SettingsManager`): `%APPDATA%\KeyboardChanger\settings.json`,
  written through a temporary file. A missing, unreadable or malformed file falls
  back to defaults with a readable warning; values are clamped to safe ranges.
  Saving restarts the pipeline so the new buffer size and delete limit apply at
  once. The file holds preferences only — never typed text, field contents or
  window titles.
- **Typed-layout source** (`WindowsScanCodeCharacterMap`): instead of assuming one
  layout, the buffer reads the foreground thread's active input layout and uses
  the matching shipped table. An input language this application does not ship
  produces no characters, so the buffer stays empty and nothing is corrected. A
  user running the legacy Persian layout selects it explicitly, because Windows
  uses the same language id for both Persian variants.
- **Start-up** (`AutoStartManager`): the per-user `Run` key, no elevation, no
  service, no scheduled task.

The executable starts as a tray-only process and exits cleanly. The windows and the
suggestion flow have not been driven on a real desktop yet; that belongs to Phase 7.

### Phase 7 — desktop verification (automated part done)

The published single-file build was started from an empty folder on a real
desktop: it stays alive and responsive, writes no error dialog, idles at 0 % CPU
with a 54 MB private working set, and a second launch is handed to the running
instance (which shows its dashboard) instead of installing a second hook. That
was the first time the dashboard window was rendered outside a test.

What no automation can check here is the correction itself: the hook ignores
`LLKHF_INJECTED` events on purpose, so `SendKeys`/`SendInput`/Playwright produce
no buffered characters and any "pass" from them would be false. The interactive
matrix (both directions, every application class, password fields, the medium
suggestion popup, multi-monitor, DPI, Win+L, elevated windows) is therefore
reported as **not run** in [`docs/manual-test-log.md`](docs/manual-test-log.md),
which also records the five bugs this session found and fixed.

### Phase 8 — publish and installer (done)

`dotnet publish` produces a 172 MB self-contained single file and
`installer/KeyboardChanger.iss` a 49 MB per-user installer. The silent
install/run/uninstall cycle was executed: files, Start Menu shortcut, version
metadata, a running responsive process, no imposed autostart, and a clean removal
that also clears a seeded `Run` value. Details and the exact commands are in
"Publish and install" above.

## Remaining work

Phases 1–6 and the mechanical part of 7–8 are done and verified by build, 415
tests and real processes (published exe, installer). What is left needs a person
at the keyboard: the interactive matrix in
[`docs/manual-test-log.md`](docs/manual-test-log.md) §۲ (typing a real
correction, undo, every application class, password fields, the suggestion
popup, multi-monitor, DPI, session lock). [`docs/REMAINING-WORK.md`](docs/REMAINING-WORK.md)
keeps the rest of the quality backlog.

## Known limitations (honest list)

- **Elevated applications:** a non-elevated process cannot hook or inject into
  elevated windows. The application will skip them and say so; it will not
  bypass UIPI or auto-elevate silently.
- **Password fields:** Windows offers no universal "this control is a password"
  flag across all UI frameworks. UI Automation plus Edit-control detection
  covers standard Win32/WinForms/WPF/browser fields; if detection fails the
  monitor pauses instead of risking a replacement.
- **UWP/Chromium internals:** UIA text access varies; replacement relies on
  normal keyboard input, which works, but verification before undo may be
  limited in those apps.
- **Dictionary coverage:** SCOWL is US-English oriented and the Persian lists are
  corpus/dictionary derived. Rare names, brand-new slang and specialised
  technical terms may be missing; the scoring engine treats unknown tokens as
  neutral, so a missing word never forces a correction.
- **ZWNJ:** Persian entries are stored without zero-width joiners, so
  `می‌خواهم` and `میخواهم` share one entry. This matches how people type, but it
  means the dictionaries cannot distinguish those spellings.
- **Phonetic typing** (`slh khoobi`) is intentionally not supported — see above.
- **No correction has been applied to a real text field yet.** The readable
  parts of the desktop shell are verified (the dashboard renders, the tray icon
  loads, the single-instance hand-off works, the process exits cleanly), but the
  tray menu, the suggestion popup and the actual replacement/undo were never
  driven by a human on this machine — see
  [`docs/manual-test-log.md`](docs/manual-test-log.md).
- **Active-layout detection only knows the shipped layouts.** US English and the
  Persian layouts are mapped; another active input language yields an empty
  buffer, so nothing is corrected there until a table for it is added. Both
  Persian variants share one Windows language id, so automatic mode assumes the
  standard layout and the legacy layout must be selected in the settings.
- **The layout switch depends on the target application.** `WM_INPUTLANGCHANGEREQUEST`
  is honoured by Notepad, Word, browsers, VS Code and most Win32/WPF/WinForms
  controls; an application that implements its own layout handling may ignore it,
  in which case the text is corrected but the layout stays as it was. The switch
  only uses layouts that are installed on the machine.
- **The installer is unsigned.** Windows SmartScreen will warn on first run of
  `KeyboardChanger-Setup-1.0.0.exe`; there is no code-signing certificate in this
  project.
- **The published build is large** (172 MB single file, 49 MB installer): a
  self-contained WPF app cannot be trimmed, and ReadyToRun adds its native
  images on top.

## Privacy

The core library has no I/O, no network code and no logging. Typed text is never
written to disk; future settings store only preferences and aggregate counters.
The dictionary data is local. There is no analytics or telemetry endpoint.
