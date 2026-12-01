using KeyboardChanger.Core.Input;

namespace KeyboardChanger.Core.Tests.Input;

public class NonBlockingFieldProbeTests
{
    [Fact]
    public void The_first_question_answers_unknown_without_waiting()
    {
        using var started = new ManualResetEventSlim();
        using var gate = new ManualResetEventSlim();
        var inner = new ScriptedProbe(_ =>
        {
            started.Set();
            gate.Wait(TimeSpan.FromSeconds(5));
            return FieldSecurity.Secure;
        });

        using var probe = new NonBlockingFieldProbe(inner);

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
        Assert.True(started.Wait(TimeSpan.FromSeconds(5)));

        gate.Set();

        Assert.True(SpinWait.SpinUntil(() => probe.Probe(7) == FieldSecurity.Secure, TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void The_cached_answer_is_returned_without_another_probe()
    {
        var inner = new ScriptedProbe(_ => FieldSecurity.NotSecure);
        using var probe = new NonBlockingFieldProbe(inner);

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
        Assert.True(SpinWait.SpinUntil(() => probe.Probe(7) == FieldSecurity.NotSecure, TimeSpan.FromSeconds(5)));

        probe.Probe(7);
        probe.Probe(7);

        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public void An_expired_answer_is_refreshed_in_the_background()
    {
        var time = new ManualTimeProvider();
        var inner = new ScriptedProbe(_ => FieldSecurity.NotSecure);
        using var probe = new NonBlockingFieldProbe(inner, TimeSpan.FromSeconds(1), time);

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
        Assert.True(SpinWait.SpinUntil(() => probe.Probe(7) == FieldSecurity.NotSecure, TimeSpan.FromSeconds(5)));

        time.Advance(TimeSpan.FromSeconds(2));

        // The stale answer is still returned immediately; the refresh happens behind it.
        Assert.Equal(FieldSecurity.NotSecure, probe.Probe(7));
        Assert.True(SpinWait.SpinUntil(() => inner.Calls >= 2, TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void A_failing_probe_is_treated_as_unknown()
    {
        var inner = new ScriptedProbe(_ => throw new InvalidOperationException("UIA is unavailable"));
        using var probe = new NonBlockingFieldProbe(inner);

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
        Assert.True(SpinWait.SpinUntil(() => inner.Calls >= 1, TimeSpan.FromSeconds(5)));

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
    }

    [Fact]
    public void Forget_drops_the_cached_answer()
    {
        var inner = new ScriptedProbe(_ => FieldSecurity.NotSecure);
        using var probe = new NonBlockingFieldProbe(inner);

        probe.Probe(7);
        Assert.True(SpinWait.SpinUntil(() => probe.Probe(7) == FieldSecurity.NotSecure, TimeSpan.FromSeconds(5)));

        probe.Forget(7);

        Assert.Equal(FieldSecurity.Unknown, probe.Probe(7));
    }

    [Fact]
    public void Each_target_is_cached_separately()
    {
        var inner = new ScriptedProbe(id => id == 7 ? FieldSecurity.NotSecure : FieldSecurity.Secure);
        using var probe = new NonBlockingFieldProbe(inner);

        Assert.True(SpinWait.SpinUntil(() => probe.Probe(7) == FieldSecurity.NotSecure, TimeSpan.FromSeconds(5)));
        Assert.True(SpinWait.SpinUntil(() => probe.Probe(8) == FieldSecurity.Secure, TimeSpan.FromSeconds(5)));
    }

    private sealed class ScriptedProbe : IFieldSecurityProbe
    {
        private readonly Func<long, FieldSecurity> _script;
        private int _calls;

        public ScriptedProbe(Func<long, FieldSecurity> script) => _script = script;

        public int Calls => Volatile.Read(ref _calls);

        public FieldSecurity Probe(long targetId)
        {
            Interlocked.Increment(ref _calls);
            return _script(targetId);
        }
    }
}
