namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// An immutable description of a keyboard layout as a set of
/// <see cref="PhysicalKey"/> to character mappings.
/// A layout can be queried in both directions: which key produces a character,
/// and which character a key produces.
/// </summary>
public sealed class KeyboardLayout
{
    private readonly Dictionary<PhysicalKey, char> _keyToCharacter;
    private readonly Dictionary<char, IReadOnlyList<PhysicalKey>> _characterToKeys;

    private KeyboardLayout(
        string id,
        string name,
        string languageTag,
        Dictionary<PhysicalKey, char> keyToCharacter,
        Dictionary<char, IReadOnlyList<PhysicalKey>> characterToKeys)
    {
        Id = id;
        Name = name;
        LanguageTag = languageTag;
        _keyToCharacter = keyToCharacter;
        _characterToKeys = characterToKeys;

        CharacterMap = characterToKeys.ToDictionary(pair => pair.Key, pair => pair.Value[0]);
        AmbiguousCharacters = characterToKeys
            .Where(pair => pair.Value.Count > 1)
            .Select(pair => pair.Key)
            .OrderBy(character => character)
            .ToArray();
    }

    /// <summary>Keyboard layout identifier (KLID), for example <c>00050429</c>.</summary>
    public string Id { get; }

    /// <summary>Human readable layout name, for example <c>Persian (Standard)</c>.</summary>
    public string Name { get; }

    /// <summary>BCP-47 language tag of the layout, for example <c>fa-IR</c>.</summary>
    public string LanguageTag { get; }

    /// <summary>Character produced by every mapped physical key state.</summary>
    public IReadOnlyDictionary<PhysicalKey, char> KeyMap => _keyToCharacter;

    /// <summary>
    /// Primary key for every character in the layout. When a character can be
    /// produced by more than one key (for example the ZWNJ), the first key in the
    /// layout table wins; all keys are available through <see cref="GetKeys"/>.
    /// </summary>
    public IReadOnlyDictionary<char, PhysicalKey> CharacterMap { get; }

    /// <summary>Number of mapped key states (characters per key times shift states).</summary>
    public int MappingCount => _keyToCharacter.Count;

    /// <summary>Number of distinct characters the layout can produce.</summary>
    public int DistinctCharacterCount => CharacterMap.Count;

    /// <summary>Characters that more than one key state can produce, sorted by code point.</summary>
    public IReadOnlyList<char> AmbiguousCharacters { get; }

    /// <summary>
    /// Builds a layout from key-to-character entries. Duplicate characters are
    /// allowed (they stay reachable through <see cref="GetKeys"/>); duplicate key
    /// states keep the first entry. Control characters are ignored because they
    /// are not text produced by the character block.
    /// </summary>
    public static KeyboardLayout FromEntries(
        string id,
        string name,
        string languageTag,
        IEnumerable<KeyboardLayoutEntry> entries)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageTag);
        ArgumentNullException.ThrowIfNull(entries);

        var keyToCharacter = new Dictionary<PhysicalKey, char>();
        var keysByCharacter = new Dictionary<char, List<PhysicalKey>>();

        foreach (var entry in entries)
        {
            if (char.IsControl(entry.Character))
            {
                continue;
            }

            if (!keyToCharacter.TryAdd(entry.Key, entry.Character))
            {
                continue;
            }

            if (!keysByCharacter.TryGetValue(entry.Character, out var keys))
            {
                keys = new List<PhysicalKey>(1);
                keysByCharacter.Add(entry.Character, keys);
            }

            keys.Add(entry.Key);
        }

        if (keyToCharacter.Count == 0)
        {
            throw new KeyboardLayoutDataException($"Keyboard layout '{name}' contains no usable mappings.");
        }

        var characterToKeys = keysByCharacter.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<PhysicalKey>)pair.Value.AsReadOnly());

        return new KeyboardLayout(id, name, languageTag, keyToCharacter, characterToKeys);
    }

    /// <summary>Gets the key state that produces <paramref name="character"/> in this layout.</summary>
    public bool TryGetKey(char character, out PhysicalKey key) => CharacterMap.TryGetValue(character, out key);

    /// <summary>Gets the character this layout produces for a key state.</summary>
    public bool TryGetCharacter(PhysicalKey key, out char character) => _keyToCharacter.TryGetValue(key, out character);

    /// <summary>Gets every key state that produces <paramref name="character"/>; empty when absent.</summary>
    public IReadOnlyList<PhysicalKey> GetKeys(char character) =>
        _characterToKeys.TryGetValue(character, out var keys) ? keys : Array.Empty<PhysicalKey>();

    public override string ToString() => $"{Name} ({Id})";
}
