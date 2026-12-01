namespace KeyboardChanger.Core.Input;

public enum FieldSecurity
{
    /// <summary>The probe could not tell. Treated as secure by default.</summary>
    Unknown = 0,
    Secure = 1,
    NotSecure = 2,
}

/// <summary>Answers whether the focused field of a window is a password field.</summary>
public interface IFieldSecurityProbe
{
    FieldSecurity Probe(long targetId);

    void Invalidate() { }
}
