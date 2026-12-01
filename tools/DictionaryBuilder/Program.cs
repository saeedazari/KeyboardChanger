using System.Globalization;
using System.Text;
using KeyboardChanger.Core.Dictionaries;

namespace KeyboardChanger.Tools.DictionaryBuilder;

/// <summary>
/// Converts the pinned raw dictionary downloads into the normalised, tiered files
/// that are embedded in <c>KeyboardChanger.Core</c>.
/// </summary>
/// <remarks>
/// Usage: <c>dotnet run --project tools/DictionaryBuilder -- [--raw DIR] [--output DIR]</c>
/// The default paths are relative to the repository root, so run it from there.
/// The output is deterministic: words are sorted ordinally, the file is UTF-8
/// without a BOM and uses <c>\n</c> line endings.
/// </remarks>
internal static class Program
{
    /// <summary>SCOWL bands that are shipped, most common first.</summary>
    private static readonly int[] ScowlLevels = [10, 20, 35, 40, 50, 55, 60];

    /// <summary>SCOWL categories that are shipped. <c>english-upper</c> is skipped because it duplicates other lists.</summary>
    private static readonly string[] ScowlCategories =
    [
        "english-words",
        "english-proper-names",
        "english-abbreviations",
        "english-contractions",
    ];

    private static int Main(string[] args)
    {
        try
        {
            string rawDirectory = Path.GetFullPath(GetOption(args, "--raw") ?? "resources/dictionaries/raw");
            string outputDirectory = Path.GetFullPath(GetOption(args, "--output") ?? "resources/dictionaries");

            Console.WriteLine($"Raw sources : {rawDirectory}");
            Console.WriteLine($"Output      : {outputDirectory}");

            Dictionary<string, int> english = BuildEnglish(Path.Combine(rawDirectory, "scowl-2020.12.07", "final"));
            Dictionary<string, int> persian = BuildPersian(rawDirectory);

            Directory.CreateDirectory(outputDirectory);
            WriteDictionary(Path.Combine(outputDirectory, "english.txt"), english);
            WriteDictionary(Path.Combine(outputDirectory, "persian.txt"), persian);

            Report("English", english);
            Report("Persian", persian);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"ERROR: {exception.Message}");
            return 1;
        }
    }

    private static Dictionary<string, int> BuildEnglish(string finalDirectory)
    {
        if (!Directory.Exists(finalDirectory))
        {
            throw new DirectoryNotFoundException(
                $"SCOWL directory '{finalDirectory}' was not found. Run tools/fetch-dictionaries.sh first.");
        }

        var words = new Dictionary<string, int>(StringComparer.Ordinal);
        long rejected = 0;

        for (int index = 0; index < ScowlLevels.Length; index++)
        {
            int tier = index + 1;
            foreach (string category in ScowlCategories)
            {
                string path = Path.Combine(finalDirectory, $"{category}.{ScowlLevels[index]}");
                if (!File.Exists(path))
                {
                    continue;
                }

                foreach (string line in File.ReadLines(path))
                {
                    if (!DictionaryWordNormalizer.TryNormalize(Language.English, line, out string word))
                    {
                        rejected++;
                        continue;
                    }

                    if (!words.TryGetValue(word, out int existingTier) || tier < existingTier)
                    {
                        words[word] = tier;
                    }
                }
            }
        }

        Console.WriteLine($"English: {words.Count} words kept, {rejected} source lines skipped.");
        return words;
    }

    private static Dictionary<string, int> BuildPersian(string rawDirectory)
    {
        var sources = new (string File, int Tier)[]
        {
            ("jadijadi-words.txt", 1),
            ("jadijadi-stop_words.txt", 1),
            ("jadijadi-persian_stop_words.txt", 1),
            ("persian-lexicon-words.txt", 2),
            ("jadijadi-internet_words.txt", 3),
        };

        var words = new Dictionary<string, int>(StringComparer.Ordinal);
        long rejected = 0;

        foreach ((string file, int tier) in sources)
        {
            string path = Path.Combine(rawDirectory, file);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"Persian source '{path}' was not found. Run tools/fetch-dictionaries.sh first.", path);
            }

            foreach (string line in File.ReadLines(path))
            {
                if (!DictionaryWordNormalizer.TryNormalize(Language.Persian, line, out string word))
                {
                    rejected++;
                    continue;
                }

                if (!words.TryGetValue(word, out int existingTier) || tier < existingTier)
                {
                    words[word] = tier;
                }
            }
        }

        Console.WriteLine($"Persian: {words.Count} words kept, {rejected} source lines skipped.");
        return words;
    }

    private static void WriteDictionary(string path, Dictionary<string, int> words)
    {
        var builder = new StringBuilder(words.Count * 16);
        foreach (KeyValuePair<string, int> entry in words.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder
                .Append(entry.Key)
                .Append('\t')
                .Append(entry.Value.ToString(CultureInfo.InvariantCulture))
                .Append('\n');
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        Console.WriteLine($"Wrote {path} ({new FileInfo(path).Length:N0} bytes)");
    }

    private static void Report(string name, Dictionary<string, int> words)
    {
        string tiers = string.Join(
            ", ",
            words.Values
                .GroupBy(tier => tier)
                .OrderBy(group => group.Key)
                .Select(group => $"tier {group.Key}: {group.Count():N0}"));

        Console.WriteLine($"{name} tiers: {tiers}");
    }

    private static string? GetOption(string[] args, string name)
    {
        for (int index = 0; index < args.Length - 1; index++)
        {
            if (string.Equals(args[index], name, StringComparison.Ordinal))
            {
                return args[index + 1];
            }
        }

        return null;
    }
}
