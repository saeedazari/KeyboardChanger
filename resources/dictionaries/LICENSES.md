# Dictionary data — sources, versions and licenses

`english.txt` and `persian.txt` in this folder are the offline word lists that
`KeyboardChanger.Core` embeds. They are **derived** files: they are generated
from the sources below by `tools/DictionaryBuilder` and are committed so the
application never needs a network connection or a download step at runtime.

| Derived file | Words | Built from |
| --- | ---: | --- |
| `english.txt` | 79,139 | SCOWL 2020.12.07, bands 10–60 |
| `persian.txt` | 72,397 | `samanvp/persian-lexicon`, `jadijadi/persianwords` |

Generated 2026-11-21 with the pins and hashes listed below.

## Sources

### 1. SCOWL (Spell Checker Oriented Word Lists) 2020.12.07 — English

- Author: Kevin Atkinson and contributors; <https://wordlist.aspell.net/>
- License: permissive, MIT-like. The copyright notice and permission notice
  must appear in all copies and in supporting documentation; the full text is
  reproduced in `licenses/SCOWL-Copyright.txt` and is part of this repository.
- Used bands: `english-words`, `english-proper-names`, `english-abbreviations`
  and `english-contractions` at levels 10, 20, 35, 40, 50, 55 and 60.
  `english-upper.*` is not used because it repeats the other lists in capitals.
- `final/english-words.*` are per-level bands, not cumulative lists, so the band
  a word first appears in is its tier.

### 2. samanvp/persian-lexicon — Persian

- Repository: <https://github.com/samanvp/persian-lexicon>
- Pinned commit: `93e1b70264fd1fdadf4397aa2a5dc5b95a7300d6`
- License: MIT, Copyright (c) 2022 Saman Vaisipour. Full text:
  `licenses/persian-lexicon-MIT.txt`.
- Source file: `data/persian-words.txt` (about 70k words, derived from the
  Uppsala Persian Corpus).

### 3. jadijadi/persianwords — Persian

- Repository: <https://github.com/jadijadi/persianwords>
- Pinned commit: `38ff37dfc33d49eed83f194d4bebf81cc700f2d7`
- License: CC0-1.0 (public domain dedication), as declared by the repository.
- Source files: `words.txt`, `stop_words.txt`, `persian_stop_words.txt` and
  `internet_words.txt`.
- Not used: `persian_dict_19k.txt` (it is a dictionary with definitions, not a
  word list), `sorted_words.txt` (a duplicate of `internet_words.txt`) and the
  topical lists (films, books, cars, …) which contain multi-word titles.

## Acquisition and verification

`tools/fetch-dictionaries.sh` downloads every source into
`resources/dictionaries/raw/` (git-ignored) and verifies a pinned SHA-256
before it is used. Already-present files are re-verified and skipped.

| File | SHA-256 |
| --- | --- |
| `scowl-2020.12.07.tar.gz` | `5587667caa20c4891390c2d42dbb4d5c4c3f41bee77af1457ece3ba23fb859cc` |
| `persian-lexicon-words.txt` | `91117dea38e6e965f88fa40ca7a26091288d508e8a0a9b7bc5c71e3c482b9a6e` |
| `jadijadi-words.txt` | `baa09c816c57a9aedda263a9ab8330aeb3ddf25ce6bab7389735bb023af76acf` |
| `jadijadi-stop_words.txt` | `9cede0051d9a095a97a8258129f1f4a7b6d94ec139cfdb939d9d3a6fcce1df2d` |
| `jadijadi-persian_stop_words.txt` | `603044cc0d395446d75dfcad4ac74b25364acaa0b3df14ea242a27cbbfeb4984` |
| `jadijadi-internet_words.txt` | `d0f17789fe67b08300a59d71d4696fdbe5c2636bbe5069b57038238c59929708` |

To rebuild the committed files:

```bash
./tools/fetch-dictionaries.sh
dotnet run --project tools/DictionaryBuilder
```

## Derived file format

- UTF-8 **without** a byte-order mark, `\n` line endings.
- One entry per line: `word<TAB>tier`, sorted with ordinal comparison so the
  output is byte-for-byte reproducible.
- `tier` starts at 1 for the most common band of the language; higher numbers are
  rarer words. The scoring engine uses it as a coarse frequency signal.

### English tiers

Tier = position of the SCOWL band in the shipped sequence, so
tier 1 = SCOWL level 10 (the most common English words, including the Moby
1000-word list), tier 2 = level 20, tier 3 = level 35, tier 4 = level 40,
tier 5 = level 50, tier 6 = level 55 and tier 7 = level 60.

### Persian tiers

| Tier | Sources |
| ---: | --- |
| 1 | `jadijadi/words.txt` (common words) and both stop-word lists |
| 2 | `samanvp/persian-lexicon` corpus lexicon |
| 3 | `jadijadi/internet_words.txt` (colloquial/technical internet words) |

## Normalisation applied to every entry

Performed by `DictionaryWordNormalizer`, the same code the runtime uses, so a
lookup can never miss a word because of folding differences:

- English: lowercased; only the letters `a`–`z` are accepted.
- Persian: `PersianTextNormalizer` folds Arabic `ي`, `ك`, `ى` and Arabic-Indic
  digits; ZWNJ and ZWJ are then removed and only Persian letters are accepted.
  This means `می‌خواهم` and `میخواهم` are the same entry, which matches what users
  actually type with the Persian layout.
- Words shorter than 2 or longer than 30 characters are rejected.
- Multi-word entries, punctuation, digits, diacritics and Latin text inside
  Persian entries are rejected and counted by the builder (it prints how many
  source lines were skipped).

Nothing in these files is hand-made, and no word is invented. Names, technical
terms, abbreviations and identifiers that are missing from the lists are treated
as neutral tokens by the scoring engine rather than as errors.
