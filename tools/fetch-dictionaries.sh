#!/usr/bin/env bash
# Re-downloads the raw dictionary sources used by KeyboardChanger and verifies
# every file against a pinned SHA-256. Requires network access; the application
# itself never does. Downloads land in resources/dictionaries/raw (git-ignored);
# tools/DictionaryBuilder turns them into the committed, normalised word lists.
set -euo pipefail

cd "$(dirname "$0")/../resources/dictionaries/raw"

SCOWL_VERSION="2020.12.07"
PERSIAN_LEXICON_COMMIT="93e1b70264fd1fdadf4397aa2a5dc5b95a7300d6"
JADIJADI_COMMIT="38ff37dfc33d49eed83f194d4bebf81cc700f2d7"

# Downloads $1 into $2 unless the file is already present with hash $3.
fetch() {
    local url="$1" file="$2" sha="$3"

    if [[ -f "$file" ]] && printf '%s  %s\n' "$sha" "$file" | sha256sum -c --status -; then
        echo "cached   $file"
        return
    fi

    echo "download $file"
    # --ssl-no-revoke works around machines where the schannel revocation server
    # is unreachable; remove it if your network does not need it.
    curl -fsSL --ssl-no-revoke --retry 3 --retry-all-errors --retry-delay 2 \
        -o "$file.part" "$url"

    local actual
    actual="$(sha256sum "$file.part" | cut -d' ' -f1)"
    if [[ "$actual" != "$sha" ]]; then
        echo "SHA-256 mismatch for $file: expected $sha, got $actual" >&2
        rm -f "$file.part"
        exit 1
    fi

    mv "$file.part" "$file"
}

fetch \
    "https://downloads.sourceforge.net/project/wordlist/SCOWL/${SCOWL_VERSION}/scowl-${SCOWL_VERSION}.tar.gz" \
    "scowl-${SCOWL_VERSION}.tar.gz" \
    "5587667caa20c4891390c2d42dbb4d5c4c3f41bee77af1457ece3ba23fb859cc"

fetch \
    "https://raw.githubusercontent.com/samanvp/persian-lexicon/${PERSIAN_LEXICON_COMMIT}/data/persian-words.txt" \
    "persian-lexicon-words.txt" \
    "91117dea38e6e965f88fa40ca7a26091288d508e8a0a9b7bc5c71e3c482b9a6e"

fetch \
    "https://raw.githubusercontent.com/jadijadi/persianwords/${JADIJADI_COMMIT}/words.txt" \
    "jadijadi-words.txt" \
    "baa09c816c57a9aedda263a9ab8330aeb3ddf25ce6bab7389735bb023af76acf"

fetch \
    "https://raw.githubusercontent.com/jadijadi/persianwords/${JADIJADI_COMMIT}/stop_words.txt" \
    "jadijadi-stop_words.txt" \
    "9cede0051d9a095a97a8258129f1f4a7b6d94ec139cfdb939d9d3a6fcce1df2d"

fetch \
    "https://raw.githubusercontent.com/jadijadi/persianwords/${JADIJADI_COMMIT}/persian_stop_words.txt" \
    "jadijadi-persian_stop_words.txt" \
    "603044cc0d395446d75dfcad4ac74b25364acaa0b3df14ea242a27cbbfeb4984"

fetch \
    "https://raw.githubusercontent.com/jadijadi/persianwords/${JADIJADI_COMMIT}/internet_words.txt" \
    "jadijadi-internet_words.txt" \
    "d0f17789fe67b08300a59d71d4696fdbe5c2636bbe5069b57038238c59929708"

if [[ ! -d "scowl-${SCOWL_VERSION}/final" ]]; then
    echo "extract  scowl-${SCOWL_VERSION}.tar.gz"
    tar xzf "scowl-${SCOWL_VERSION}.tar.gz"
fi

echo
echo "All dictionary sources verified. Next:"
echo "  dotnet run --project tools/DictionaryBuilder"
