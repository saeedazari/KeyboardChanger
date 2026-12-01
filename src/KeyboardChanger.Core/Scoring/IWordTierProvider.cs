namespace KeyboardChanger.Core.Scoring;

/// <summary>
/// Looks up the frequency tier of a word: <c>1</c> is the most common band,
/// higher numbers are rarer words, <see langword="null"/> means the word is
/// unknown to this provider.
/// </summary>
public interface IWordTierProvider
{
    /// <summary>Gets the tier of <paramref name="normalizedWord"/>, or <see langword="null"/>.</summary>
    int? GetTier(string normalizedWord);
}
