using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;
using KeyboardChanger.Desktop;
using KeyboardChanger.Desktop.Settings;
using KeyboardChanger.Desktop.Views;

namespace KeyboardChanger.Desktop.Tests;

/// <summary>
/// XAML is compiled by the build, but resource lookups and window construction only fail at
/// runtime. This creates the real dashboard and suggestion window on an STA thread without
/// showing them, so a broken style key or x:Class wiring fails the suite instead of the tray.
/// </summary>
public sealed class UiSmokeTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "KeyboardChanger.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void The_windows_load_with_the_application_resources()
    {
        RunOnStaThread(() =>
        {
            var application = new App();
            application.InitializeComponent();

            using var host = new AppHost(new SettingsManager(_directory));
            var dashboard = new MainWindow(host);
            var suggestion = new SuggestionWindow();

            Assert.NotNull(dashboard.Content);
            Assert.NotNull(suggestion.Content);

            suggestion.Close();
            dashboard.AllowClose();
            dashboard.Close();
        });
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
