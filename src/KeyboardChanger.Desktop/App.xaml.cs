using System;
using System.Windows;
using System.Windows.Threading;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Desktop.Settings;
using KeyboardChanger.Desktop.Startup;
using KeyboardChanger.Desktop.Tray;
using KeyboardChanger.Desktop.Views;

namespace KeyboardChanger.Desktop;

/// <summary>
/// Tray-only startup: the dashboard window is created but kept hidden, so closing it leaves the
/// hook running. Every long-lived object is owned here and disposed on exit.
/// </summary>
public partial class App : Application
{
    private SingleInstanceGuard? _singleInstance;
    private AppHost? _host;
    private TrayIconController? _tray;
    private MainWindow? _mainWindow;
    private SuggestionWindow? _suggestion;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // A second launch must not install a second hook: it wakes the running instance and
        // leaves. The activation has to hop to this thread because the listener runs behind it.
        _singleInstance = SingleInstanceGuard.TryAcquire(
            () => Dispatcher.BeginInvoke(new Action(ShowMainWindow)));

        if (_singleInstance is null)
        {
            Shutdown();
            return;
        }

        try
        {
            Start();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"KeyboardChanger could not start.\n\n{exception.Message}",
                "KeyboardChanger",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private void Start()
    {
        var host = new AppHost(new SettingsManager());
        _host = host;

        _mainWindow = new MainWindow(host);
        _suggestion = new SuggestionWindow();
        _suggestion.ApplyRequested += (_, plan) => host.ApplySuggestion(plan);

        _tray = new TrayIconController(host);
        _tray.SettingsRequested += (_, _) => ShowMainWindow();
        _tray.EnabledToggled += (_, enabled) => host.SetEnabled(enabled);
        _tray.ExitRequested += (_, _) => ExitApplication();

        host.SuggestionAvailable += OnSuggestionAvailable;
        host.StateChanged += (_, _) => _tray?.Update();

        host.Start();

        if (host.LoadWarning is not null)
        {
            _tray.ShowWarning(host.LoadWarning);
        }

        if (host.LastError is not null)
        {
            _tray.ShowWarning($"Keyboard monitoring is not running: {host.LastError}");
        }
    }

    private void OnSuggestionAvailable(object? sender, CorrectionPlan plan)
    {
        if (_suggestion is null || _host is null)
        {
            return;
        }

        _suggestion.ShowSuggestion(plan, TimeSpan.FromSeconds(_host.Settings.SuggestionSeconds));
    }

    private void ShowMainWindow()
    {
        _mainWindow?.ShowFromTray();
    }

    private void ExitApplication()
    {
        _suggestion?.Close();
        _mainWindow?.AllowClose();
        _mainWindow?.Close();
        _host?.Dispose();
        Shutdown();
    }

    private void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Unexpected error:\n\n{e.Exception.Message}",
            "KeyboardChanger",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }
}
