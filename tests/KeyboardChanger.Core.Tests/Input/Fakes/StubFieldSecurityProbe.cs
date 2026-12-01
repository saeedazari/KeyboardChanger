using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

internal sealed class StubFieldSecurityProbe : IFieldSecurityProbe
{
    private readonly Dictionary<long, FieldSecurity> _byTarget = new();

    public int ProbeCount { get; private set; }

    public StubFieldSecurityProbe Returns(FieldSecurity security, long targetId = 7)
    {
        _byTarget[targetId] = security;
        return this;
    }

    public FieldSecurity Probe(long targetId)
    {
        ProbeCount++;
        return _byTarget.TryGetValue(targetId, out var security) ? security : FieldSecurity.Unknown;
    }
}
