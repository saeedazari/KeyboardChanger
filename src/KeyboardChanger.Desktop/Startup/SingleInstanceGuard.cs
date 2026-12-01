using System;
using System.Threading;

namespace KeyboardChanger.Desktop.Startup;

/// <summary>
/// Keeps one tray instance per user session. The first process owns a named mutex; a second launch
/// finds it taken, asks the running instance to show its dashboard through a named event and exits
/// instead of installing a second keyboard hook.
/// </summary>
/// <remarks>
/// The names are prefixed with <c>Local\</c>, so each logged-on session (including RDP and fast user
/// switching) has its own instance instead of fighting over one name. The mutex is never released
/// explicitly: closing the handle at exit releases it, and ownership belongs to the process.
/// </remarks>
public sealed class SingleInstanceGuard : IDisposable
{
    /// <summary>The name group used by the application itself.</summary>
    public const string DefaultName = "KeyboardChanger.Instance";

    private readonly string _activationName;
    private readonly Action _onActivated;

    private Mutex? _mutex;
    private EventWaitHandle? _activation;
    private Thread? _listener;
    private volatile bool _stopping;

    private SingleInstanceGuard(string activationName, Action onActivated)
    {
        _activationName = activationName;
        _onActivated = onActivated;
    }

    /// <summary>
    /// Returns the guard for this process, or <see langword="null"/> after signalling the instance
    /// that is already running. The caller must shut down when the result is null.
    /// </summary>
    public static SingleInstanceGuard? TryAcquire(Action onActivated)
        => TryAcquire(DefaultName, onActivated);

    /// <summary>
    /// Same as <see cref="TryAcquire(Action)"/> with an explicit instance group, so tests can run
    /// side by side without colliding with the real application or with each other.
    /// </summary>
    public static SingleInstanceGuard? TryAcquire(string instanceName, Action onActivated)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);
        ArgumentNullException.ThrowIfNull(onActivated);

        string mutexName = $@"Local\{instanceName}.Mutex";
        string activationName = $@"Local\{instanceName}.Activate";

        var mutex = new Mutex(initiallyOwned: true, mutexName, out bool createdNew);

        if (!createdNew)
        {
            mutex.Dispose();
            SignalExistingInstance(activationName);
            return null;
        }

        var guard = new SingleInstanceGuard(activationName, onActivated) { _mutex = mutex };

        try
        {
            guard.StartListening();
        }
        catch
        {
            guard.Dispose();
            throw;
        }

        return guard;
    }

    public void Dispose()
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;

        try
        {
            // Wakes the listener out of WaitOne so it can observe the flag and finish.
            _activation?.Set();
        }
        catch (ObjectDisposedException)
        {
            // Raced with a previous dispose; nothing left to wake.
        }

        if (_listener is not null && _listener != Thread.CurrentThread)
        {
            _listener.Join(TimeSpan.FromSeconds(2));
        }

        _listener = null;
        _activation?.Dispose();
        _activation = null;

        // No ReleaseMutex: the handle is owned by the process, and closing it is enough.
        _mutex?.Dispose();
        _mutex = null;
    }

    private void StartListening()
    {
        _activation = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            _activationName);

        _listener = new Thread(Listen)
        {
            IsBackground = true,
            Name = "KeyboardChanger activation listener",
        };

        _listener.Start();
    }

    private void Listen()
    {
        while (!_stopping)
        {
            bool signalled;

            try
            {
                signalled = _activation!.WaitOne(TimeSpan.FromMilliseconds(500));
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (!signalled || _stopping)
            {
                continue;
            }

            try
            {
                _onActivated();
            }
            catch (Exception)
            {
                // A failed activation must not kill the process that keeps the hook alive.
            }
        }
    }

    private static void SignalExistingInstance(string activationName)
    {
        // The owner creates the event right after taking the mutex, so a launch that arrived in
        // between has to wait a moment for it to exist.
        for (int attempt = 0; attempt < 20; attempt++)
        {
            if (EventWaitHandle.TryOpenExisting(activationName, out EventWaitHandle? handle))
            {
                using (handle)
                {
                    handle.Set();
                }

                return;
            }

            Thread.Sleep(50);
        }
    }
}
