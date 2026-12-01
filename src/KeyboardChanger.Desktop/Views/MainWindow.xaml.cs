using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Desktop.Settings;

namespace KeyboardChanger.Desktop.Views;

/// <summary>
/// The dashboard: current state, the two toggles that matter while typing, the typed-layout
/// choice, counters and the last correction. Closing the window only hides it; the tray keeps the
/// application alive.
/// </summary>
public partial class MainWindow : Window
{
    private static readonly LayoutChoice[] LayoutChoices =
    {
        new("Automatic (use an installed Persian layout)", TypedLayoutMode.Automatic),
        new("Persian (Standard)", TypedLayoutMode.PersianStandard),
        new("Persian (Legacy)", TypedLayoutMode.PersianLegacy),
    };

    private static readonly Brush ActiveBackground = new SolidColorBrush(Color.FromRgb(0xEC, 0xFD, 0xF5));
    private static readonly Brush ActiveForeground = new SolidColorBrush(Color.FromRgb(0x05, 0x96, 0x69));
    private static readonly Brush PausedBackground = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF6));
    private static readonly Brush PausedForeground = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));

    private readonly AppHost _host;
    private bool _loading;
    private bool _allowClose;

    public MainWindow(AppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        InitializeComponent();

        LayoutCombo.ItemsSource = LayoutChoices;

        LoadFromSettings();

        _host.StateChanged += OnHostStateChanged;

        if (_host.LoadWarning is not null)
        {
            ShowWarning(_host.LoadWarning);
        }
    }

    /// <summary>Lets the window close for real during application shutdown.</summary>
    public void AllowClose() => _allowClose = true;

    public void ShowFromTray()
    {
        Show();

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        RefreshStatus();
        RefreshActivity();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _host.StateChanged -= OnHostStateChanged;
        base.OnClosing(e);
    }

    private void LoadFromSettings()
    {
        _loading = true;

        EnabledCheck.IsChecked = _host.Settings.Enabled;
        SuggestionsCheck.IsChecked = _host.Settings.ShowSuggestions;
        SecureCheck.IsChecked = _host.Settings.TreatUnknownFieldsAsSecure;
        AutoStartCheck.IsChecked = _host.Settings.StartWithWindows;
        SwitchLayoutCheck.IsChecked = _host.Settings.SwitchLayoutAfterCorrection;

        LayoutCombo.SelectedItem = LayoutChoices.First(choice => choice.Mode == _host.Settings.TypedLayout);
        SettingsPathText.Text = $"Settings file: {_host.SettingsPath}";

        _loading = false;

        RefreshStatus();
        RefreshActivity();
    }

    private AppSettings CollectSettings()
    {
        var choice = LayoutCombo.SelectedItem as LayoutChoice;

        return new AppSettings
        {
            Enabled = EnabledCheck.IsChecked == true,
            ShowSuggestions = SuggestionsCheck.IsChecked == true,
            TreatUnknownFieldsAsSecure = SecureCheck.IsChecked == true,
            StartWithWindows = AutoStartCheck.IsChecked == true,
            SwitchLayoutAfterCorrection = SwitchLayoutCheck.IsChecked == true,
            TypedLayout = choice?.Mode ?? TypedLayoutMode.Automatic,
            MaxCharacters = _host.Settings.MaxCharacters,
            MaximumCharactersToDelete = _host.Settings.MaximumCharactersToDelete,
            SuggestionSeconds = _host.Settings.SuggestionSeconds,
        };
    }

    private void OnHostStateChanged(object? sender, EventArgs e) => RefreshActivity();

    private void RefreshStatus()
    {
        bool active = _host.Settings.Enabled && _host.IsRunning;

        StatusPill.Background = active ? ActiveBackground : PausedBackground;
        StatusDot.Foreground = active ? ActiveForeground : PausedForeground;
        StatusText.Foreground = active ? ActiveForeground : PausedForeground;
        StatusText.Text = !_host.Settings.Enabled ? "Paused" : _host.IsRunning ? "Active" : "Not running";

        SubtitleText.Text = _host.LastError is not null
            ? _host.LastError
            : _host.Settings.Enabled
                ? "Watching for text typed with the wrong keyboard layout."
                : "Corrections are paused. Your typing is not being observed.";
    }

    private void RefreshActivity()
    {
        CorrectionsText.Text = _host.Corrections.ToString(CultureInfo.InvariantCulture);
        UndosText.Text = _host.Undos.ToString(CultureInfo.InvariantCulture);

        CorrectionPlan? plan = _host.LastCorrection;

        LastCorrectionText.Text = plan is null
            ? "Nothing corrected yet."
            : $"{plan.TypedText}  \u2192  {plan.ReplacementText}";

        LastCorrectionTime.Text = plan is null || _host.LastCorrectionAt is null
            ? string.Empty
            : _host.LastCorrectionAt.Value.LocalDateTime.ToString("g", CultureInfo.CurrentCulture);

        RefreshStatus();
    }

    private void ShowWarning(string message)
    {
        WarningText.Text = message;
        WarningCard.Visibility = Visibility.Visible;
    }

    private void OnEnabledChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _host.SetEnabled(EnabledCheck.IsChecked == true);
        RefreshStatus();
    }

    private void OnAutoStartChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        SaveStatusText.Text = "Save the settings to apply the start-up change.";
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        bool saved = _host.TrySaveSettings(CollectSettings(), out string? error);

        SaveStatusText.Text = saved
            ? error is null
                ? "Settings saved."
                : $"Settings saved, but: {error}"
            : error ?? "The settings could not be saved.";

        RefreshStatus();
        RefreshActivity();
    }

    private void OnHideClick(object sender, RoutedEventArgs e) => Hide();

    private void OnOpenFolderClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_host.SettingsFolder);

            using Process process = Process.Start(new ProcessStartInfo
            {
                FileName = _host.SettingsFolder,
                UseShellExecute = true,
            })!;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or Win32Exception)
        {
            MessageBox.Show(
                $"Could not open {_host.SettingsFolder}.\n\n{exception.Message}",
                "KeyboardChanger",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private sealed record LayoutChoice(string Label, TypedLayoutMode Mode)
    {
        public override string ToString() => Label;
    }
}
