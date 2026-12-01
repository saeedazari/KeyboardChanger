using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Replacement;

internal sealed class FakeForegroundTargetProvider : IForegroundTargetProvider
{
    public FakeForegroundTargetProvider(long targetId = 7) => ForegroundTargetId = targetId;

    public long ForegroundTargetId { get; set; }
}
