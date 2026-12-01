using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Core.Tests.Replacement;

/// <summary>Records the layout switches a service asks for, without touching a real window.</summary>
internal sealed class FakeInputLanguageSwitcher : IInputLanguageSwitcher
{
    public List<(string LayoutId, long TargetId)> Switches { get; } = new();

    public bool Result { get; set; } = true;

    public bool TrySwitchTo(string layoutId, long targetId)
    {
        Switches.Add((layoutId, targetId));
        return Result;
    }
}
