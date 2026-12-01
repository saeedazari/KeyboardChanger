using System;
using KeyboardChanger.Core.Input;
using KeyboardChanger.Core.Layouts;
using KeyboardChanger.Core.Pipeline;
using KeyboardChanger.Core.Replacement;
using KeyboardChanger.Desktop.Settings;
using KeyboardChanger.Windows.Input;

namespace KeyboardChanger.Desktop;

/// <summary>
/// Owns the running pipeline and the settings that describe it, and exposes a small, UI-friendly
/// surface: enable/disable, save settings, accept a suggestion, counters and events.
/// </summary>
/// <remarks>
/// All pipeline events arrive on the thread that installed the hook, which is the WPF UI thread,
/// so subscribers (windows, tray icon) can touch UI objects directly. Typed text lives only in the
/// in-memory buffer and the last correction shown on the dashboard; nothing is written to disk.
/// </remarks>
public sealed class AppHost : IDisposable
{
    private readonly SettingsManager _settingsManager;

    private NonBlockingFieldProbe? _probe;
    private KeyboardCorrectionPipeline? _pipeline;
    private bool _disposed;

    public AppHost(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager ?? throw new ArgumentNullException(nameof(settingsManager));
        Settings = settingsManager.Load();
    }

    public AppSettings Settings { get; private set; }

    /// <summary>Raised when the running state or the counters changed.</summary>
    public event EventHandler? StateChanged;

    /// <summary>A medium-confidence plan that may be shown to the user.</summary>
    public event EventHandler<CorrectionPlan>? SuggestionAvailable;

    public event EventHandler<ReplacementResult>? CorrectionCompleted;

    public event EventHandler<UndoResult>? UndoCompleted;

    public string SettingsPath => _settingsManager.FilePath;

    public string SettingsFolder => _settingsManager.DirectoryPath;

    /// <summary>A warning produced while reading the settings file, if any.</summary>
    public string? LoadWarning => _settingsManager.LastLoadError;

    /// <summary>Why the pipeline is not running, if it failed to start.</summary>
    public string? LastError { get; private set; }

    public bool IsRunning => _pipeline is not null;

    public int Corrections { get; private set; }

    public int Undos { get; private set; }

    public CorrectionPlan? LastCorrection { get; private set; }

    public DateTimeOffset? LastCorrectionAt { get; private set; }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (Settings.Enabled)
        {
            StartPipeline();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetEnabled(bool enabled)
    {
        if (Settings.Enabled == enabled)
        {
            return;
        }

        Settings.Enabled = enabled;
        _settingsManager.TrySave(Settings, out _);

        if (enabled)
        {
            StartPipeline();
        }
        else
        {
            StopPipeline();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Persists the settings, applies the start-up entry and restarts the pipeline so the new
    /// buffer and safety limits take effect immediately. Returns false only when the file could
    /// not be written; <paramref name="error"/> also reports a failed registry update.
    /// </summary>
    public bool TrySaveSettings(AppSettings updated, out string? error)
    {
        ArgumentNullException.ThrowIfNull(updated);

        updated.Sanitize();

        bool saved = _settingsManager.TrySave(updated, out error);
        Settings = updated;

        if (!AutoStartManager.TryApply(updated.StartWithWindows, out string? autoStartError))
        {
            error ??= autoStartError;
        }

        StopPipeline();
        if (Settings.Enabled)
        {
            StartPipeline();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return saved;
    }

    /// <summary>Applies a suggestion the user accepted; the pipeline still re-checks everything.</summary>
    public ReplacementResult? ApplySuggestion(CorrectionPlan plan)
    {
        if (plan is null || _pipeline is null)
        {
            return null;
        }

        return _pipeline.ApplySuggestion(plan);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopPipeline();
        _disposed = true;
    }

    private void StartPipeline()
    {
        if (_pipeline is not null)
        {
            return;
        }

        LastError = null;

        var probe = new NonBlockingFieldProbe(
            new CompositeFieldProbe(new UiaPasswordProbe(), new EditControlPasswordProbe()));
        var targets = new ForegroundTargetProvider();
        probe.Probe(targets.ForegroundTargetId);
        var map = new WindowsScanCodeCharacterMap(KeyboardLayouts.UsEnglish, Settings.TypedLayout switch
        {
            TypedLayoutMode.PersianStandard => false,
            TypedLayoutMode.PersianLegacy => true,
            _ => null,
        });

        var pipeline = new KeyboardCorrectionPipeline(
            new WindowsKeyboardEventSource(),
            map,
            probe,
            CorrectionPlanner.ForEmbeddedWords(map.UseLegacyPersian),
            new SendInputTextInjector(),
            targets,
            new TextBufferOptions
            {
                MaxCharacters = Settings.MaxCharacters,
                TreatUnknownFieldsAsSecure = Settings.TreatUnknownFieldsAsSecure,
            },
            new ReplacementOptions
            {
                MaximumCharactersToDelete = Settings.MaximumCharactersToDelete,
            },
            languageSwitcher: Settings.SwitchLayoutAfterCorrection
                ? new WindowsInputLanguageSwitcher()
                : null);

        pipeline.SuggestionAvailable += OnSuggestion;
        pipeline.ReplacementCompleted += OnReplacement;
        pipeline.UndoCompleted += OnUndo;

        try
        {
            // Hooks are installed here, so this must run on the UI thread that pumps messages.
            pipeline.Start();
        }
        catch (Exception exception)
        {
            pipeline.Dispose();
            probe.Dispose();
            LastError = exception.Message;
            return;
        }

        _pipeline = pipeline;
        _probe = probe;
    }

    private void StopPipeline()
    {
        if (_pipeline is null)
        {
            return;
        }

        _pipeline.SuggestionAvailable -= OnSuggestion;
        _pipeline.ReplacementCompleted -= OnReplacement;
        _pipeline.UndoCompleted -= OnUndo;

        _pipeline.Dispose();
        _pipeline = null;

        _probe?.Dispose();
        _probe = null;
    }

    private void OnSuggestion(object? sender, CorrectionPlan plan)
    {
        if (Settings.ShowSuggestions)
        {
            SuggestionAvailable?.Invoke(this, plan);
        }
    }

    private void OnReplacement(object? sender, ReplacementResult result)
    {
        if (result.Applied && result.Plan is not null)
        {
            Corrections++;
            LastCorrection = result.Plan;
            LastCorrectionAt = DateTimeOffset.Now;
        }

        CorrectionCompleted?.Invoke(this, result);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUndo(object? sender, UndoResult result)
    {
        if (result.Succeeded)
        {
            Undos++;
        }

        UndoCompleted?.Invoke(this, result);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
