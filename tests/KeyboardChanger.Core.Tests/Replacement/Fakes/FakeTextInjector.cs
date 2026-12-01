using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Tests.Replacement;

internal sealed class FakeTextInjector : ITextInjector
{
    public List<string> Calls { get; } = new();

    public List<string> TypedTexts { get; } = new();

    public TextInjectionException? Failure { get; set; }

    public void DeleteBackwards(int characterCount)
    {
        ThrowIfConfigured();
        Calls.Add($"backspace:{characterCount}");
    }

    public void TypeText(string text)
    {
        ThrowIfConfigured();
        Calls.Add($"type");
        TypedTexts.Add(text);
    }

    private void ThrowIfConfigured()
    {
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
