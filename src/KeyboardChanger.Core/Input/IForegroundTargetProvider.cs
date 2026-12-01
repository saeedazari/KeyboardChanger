namespace KeyboardChanger.Core.Input;

/// <summary>Answers which window is currently in the foreground, as the raw event target ids use.</summary>
public interface IForegroundTargetProvider
{
    long ForegroundTargetId { get; }
}
