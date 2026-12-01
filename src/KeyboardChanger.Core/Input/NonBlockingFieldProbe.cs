using System.Collections.Concurrent;

namespace KeyboardChanger.Core.Input;

/// <summary>
/// Decorator that keeps the keyboard hook thread free: it answers from the last known result
/// immediately and refreshes it on a background thread, so a slow UI Automation call can never
/// stall typing. The first question about a target answers <see cref="FieldSecurity.Unknown"/>,
/// which the monitor treats as a password field, so nothing is touched before the probe returns.
/// </summary>
public sealed class NonBlockingFieldProbe : IFieldSecurityProbe, IDisposable
{
    private readonly IFieldSecurityProbe _inner;
    private readonly TimeSpan _refreshInterval;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<long, Entry> _entries = new();

    private bool _disposed;

    public NonBlockingFieldProbe(
        IFieldSecurityProbe inner,
        TimeSpan? refreshInterval = null,
        TimeProvider? timeProvider = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        _refreshInterval = refreshInterval ?? TimeSpan.FromSeconds(2);
        if (_refreshInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(refreshInterval),
                _refreshInterval,
                "The refresh interval must be positive.");
        }

        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public FieldSecurity Probe(long targetId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_entries.TryGetValue(targetId, out var entry))
        {
            var fresh = new Entry();
            if (_entries.TryAdd(targetId, fresh))
            {
                Start(targetId, fresh);
            }

            return FieldSecurity.Unknown;
        }

        if (_timeProvider.GetUtcNow() - entry.CheckedAt >= _refreshInterval)
        {
            Start(targetId, entry);
        }

        return entry.Value;
    }

    /// <summary>Drops the cached answer, for example when focus moved inside the same window.</summary>
    public void Forget(long targetId) => _entries.TryRemove(targetId, out _);

    public void ForgetAll() => _entries.Clear();

    public void Invalidate() => ForgetAll();

    public void Dispose() => _disposed = true;

    private void Start(long targetId, Entry entry)
    {
        if (Interlocked.CompareExchange(ref entry.InFlight, 1, 0) != 0)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                entry.Value = _inner.Probe(targetId);
            }
            catch (Exception)
            {
                // A failing probe must never break typing; an unknown field is handled as secure.
                entry.Value = FieldSecurity.Unknown;
            }
            finally
            {
                entry.CheckedAt = _timeProvider.GetUtcNow();
                Volatile.Write(ref entry.InFlight, 0);
            }
        });
    }

    private sealed class Entry
    {
        internal FieldSecurity Value;
        internal DateTimeOffset CheckedAt;
        internal int InFlight;
    }
}
