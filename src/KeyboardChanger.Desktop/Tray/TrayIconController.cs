using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using KeyboardChanger.Desktop.Settings;
using Forms = System.Windows.Forms;

namespace KeyboardChanger.Desktop.Tray;

/// <summary>
/// The tray icon and its menu. It knows nothing about windows: it raises events and the
/// application decides what to show, which keeps the tray usable before any window exists.
/// </summary>
internal sealed class TrayIconController : IDisposable
{
    private const string IconResourceName = "KeyboardChanger.Desktop.KeyboardChanger.ico";

    private readonly AppHost _host;
    private readonly Forms.NotifyIcon _icon;
    private readonly Icon _glyph;
    private readonly Forms.ToolStripMenuItem _enabledItem;

    public TrayIconController(AppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        _enabledItem = new Forms.ToolStripMenuItem("Corrections enabled");
        _enabledItem.Click += (_, _) => EnabledToggled?.Invoke(this, !_host.Settings.Enabled);

        var settingsItem = new Forms.ToolStripMenuItem("Settings\u2026");
        settingsItem.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        var folderItem = new Forms.ToolStripMenuItem("Open settings folder");
        folderItem.Click += (_, _) => OpenSettingsFolder();

        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem("KeyboardChanger") { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_enabledItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(folderItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _glyph = LoadIcon();

        _icon = new Forms.NotifyIcon
        {
            Icon = _glyph,
            Text = "KeyboardChanger",
            ContextMenuStrip = menu,
            Visible = true,
        };

        _icon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        Update();
    }

    public event EventHandler? SettingsRequested;

    public event EventHandler<bool>? EnabledToggled;

    public event EventHandler? ExitRequested;

    public void Update()
    {
        _enabledItem.Checked = _host.Settings.Enabled;
        _enabledItem.Text = _host.Settings.Enabled ? "Corrections enabled" : "Corrections paused";
        _enabledItem.Enabled = _host.LastError is null || !_host.Settings.Enabled;

        // NotifyIcon.Text is limited to 63 characters.
        string state = _host.IsRunning ? "running" : "not running";
        _icon.Text = $"KeyboardChanger \u2014 {state}, {_host.Corrections} corrected";
    }

    public void ShowWarning(string message)
    {
        _icon.ShowBalloonTip(6000, "KeyboardChanger", message, Forms.ToolTipIcon.Warning);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _glyph.Dispose();
    }

    /// <summary>
    /// The embedded icon, at the notification-area size. Falls back to the generic system icon so a
    /// missing or unreadable resource still produces a usable tray entry.
    /// </summary>
    private static Icon LoadIcon()
    {
        try
        {
            using Stream? stream = Assembly
                .GetExecutingAssembly()
                .GetManifestResourceStream(IconResourceName);

            if (stream is not null)
            {
                return new Icon(stream, Forms.SystemInformation.SmallIconSize);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IOException)
        {
            // Fall through to the system icon.
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private void OpenSettingsFolder()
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
            or System.ComponentModel.Win32Exception)
        {
            ShowWarning($"Could not open {_host.SettingsFolder}: {exception.Message}");
        }
    }
}
