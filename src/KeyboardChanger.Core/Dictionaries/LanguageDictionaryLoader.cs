using System.Globalization;

namespace KeyboardChanger.Core.Dictionaries;

/// <summary>
/// Reads the dictionaries that are embedded in <c>KeyboardChanger.Core</c> and
/// parses the same <c>word&lt;TAB&gt;tier</c> text format from any reader.
/// </summary>
public static class LanguageDictionaryLoader
{
    private const string ResourcePrefix = "KeyboardChanger.Core.Dictionaries.Data.";

    private static readonly Lazy<LanguageDictionary> EnglishDictionary =
        new(() => LoadEmbedded(Language.English), LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<LanguageDictionary> PersianDictionary =
        new(() => LoadEmbedded(Language.Persian), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Returns the embedded dictionary for <paramref name="language"/>. The first
    /// parse is cached and shared for the lifetime of the process.
    /// </summary>
    public static LanguageDictionary Get(Language language) => language switch
    {
        Language.English => EnglishDictionary.Value,
        Language.Persian => PersianDictionary.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
    };

    /// <summary>
    /// Parses the dictionary resource embedded in the core assembly. Unlike
    /// <see cref="Get"/> this always builds a fresh dictionary.
    /// </summary>
    public static LanguageDictionary LoadEmbedded(Language language)
    {
        string resourceName = ResourcePrefix + FileName(language);
        using Stream? stream = typeof(LanguageDictionaryLoader).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException(
                $"The embedded dictionary resource '{resourceName}' was not found. " +
                "Rebuild the project after running tools/DictionaryBuilder.");
        }

        using var reader = new StreamReader(stream);
        return Parse(reader, language, out _);
    }

    /// <summary>
    /// Parses <c>word&lt;TAB&gt;tier</c> lines. Blank lines and lines starting with
    /// <c>#</c> are ignored. Lines that do not have a valid word and a positive
    /// integer tier are counted in <paramref name="rejectedLineCount"/> and skipped.
    /// </summary>
    public static LanguageDictionary Parse(TextReader reader, Language language, out int rejectedLineCount)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var entries = new List<KeyValuePair<string, int>>();
        int rejected = 0;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            int separator = line.LastIndexOf('\t');
            if (separator <= 0)
            {
                rejected++;
                continue;
            }

            if (!int.TryParse(
                    line.AsSpan(separator + 1),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out int tier) || tier < 1)
            {
                rejected++;
                continue;
            }

            if (!DictionaryWordNormalizer.TryNormalize(language, line[..separator], out _))
            {
                rejected++;
                continue;
            }

            entries.Add(new KeyValuePair<string, int>(line[..separator], tier));
        }

        rejectedLineCount = rejected;
        return LanguageDictionary.Create(language, entries);
    }

    private static string FileName(Language language) => language switch
    {
        Language.English => "english.txt",
        Language.Persian => "persian.txt",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
    };
}
