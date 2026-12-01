namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// Thrown when a keyboard layout definition is missing, malformed or unusable.
/// </summary>
public sealed class KeyboardLayoutDataException : Exception
{
    public KeyboardLayoutDataException(string message) : base(message)
    {
    }

    public KeyboardLayoutDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
