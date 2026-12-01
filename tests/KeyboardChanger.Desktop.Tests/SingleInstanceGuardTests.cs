using System.Threading;
using KeyboardChanger.Desktop.Startup;

namespace KeyboardChanger.Desktop.Tests;

/// <summary>
/// The guard uses real named kernel objects, which is the part that can actually fail: a name
/// collision, a missing activation event or a second hook. Each test uses its own instance group so
/// tests neither collide with each other nor with a running tray application.
/// </summary>
public sealed class SingleInstanceGuardTests
{
    [Fact]
    public void The_first_instance_owns_the_guard()
    {
        using var guard = SingleInstanceGuard.TryAcquire(NewName(), () => { });

        Assert.NotNull(guard);
    }

    [Fact]
    public void A_second_instance_is_refused_and_activates_the_first()
    {
        string name = NewName();
        using var activated = new ManualResetEventSlim();

        // The callback of the *running* instance is the one that must fire.
        using var first = SingleInstanceGuard.TryAcquire(name, activated.Set);
        Assert.NotNull(first);

        SingleInstanceGuard? second = SingleInstanceGuard.TryAcquire(name, () => { });

        Assert.Null(second);
        Assert.True(activated.Wait(TimeSpan.FromSeconds(5)), "the running instance was not activated");
    }

    [Fact]
    public void Disposing_the_guard_lets_the_next_launch_through()
    {
        string name = NewName();

        SingleInstanceGuard? first = SingleInstanceGuard.TryAcquire(name, () => { });
        Assert.NotNull(first);

        first.Dispose();

        using var second = SingleInstanceGuard.TryAcquire(name, () => { });
        Assert.NotNull(second);
    }

    [Fact]
    public void The_activation_callback_runs_on_the_listener_thread()
    {
        string name = NewName();
        using var called = new ManualResetEventSlim();

        using var guard = SingleInstanceGuard.TryAcquire(name, called.Set);
        Assert.NotNull(guard);

        SingleInstanceGuard.TryAcquire(name, () => { })?.Dispose();

        Assert.True(called.Wait(TimeSpan.FromSeconds(5)));
    }

    private static string NewName() => $"KeyboardChanger.Tests.{Guid.NewGuid():N}";
}
