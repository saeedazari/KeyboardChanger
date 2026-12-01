namespace KeyboardChanger.Core.Replacement;

/// <summary>Thrown when the platform refused to inject key input.</summary>
public sealed class TextInjectionException : Exception
{
    public TextInjectionException(string message)
        : base(message)
    {
    }

    public TextInjectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
