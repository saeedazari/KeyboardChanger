using System;
using System.Windows;
using System.Windows.Threading;
using KeyboardChanger.Core.Replacement;

namespace KeyboardChanger.Desktop.Views;

/// <summary>
/// Non-modal suggestion for a medium-confidence correction. It never takes focus (the window is
/// created with WS_EX_NOACTIVATE), so applying it cannot invalidate the plan by moving the
/// foreground window, and typing in the editor continues uninterrupted.
/// </summary>
public partial class SuggestionWindow : Window
{
    private readonly DispatcherTimer _hideTimer;
    private CorrectionPlan? _plan;

    public SuggestionWindow()
    {
        InitializeComponent();

        _hideTimer = new DispatcherTimer();
        _hideTimer.Tick += (_, _) => HideSuggestion();
    }

    /// <summary>Raised when the user accepts the suggestion; the owner applies it.</summary>
    public event EventHandler<CorrectionPlan>? ApplyRequested;

    public void ShowSuggestion(CorrectionPlan plan, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(plan);

        _plan = plan;
        TypedText.Text = plan.TypedText;
        SuggestedText.Text = plan.ReplacementText;

        _hideTimer.Stop();
        _hideTimer.Interval = lifetime < TimeSpan.FromSeconds(2) ? TimeSpan.FromSeconds(2) : lifetime;
        _hideTimer.Start();

        if (!IsVisible)
        {
            // ShowActivated=False keeps the editor in front; no Activate() call here on purpose.
            Show();
        }

        UpdateLayout();
        PlaceBottomRight();
    }

    public void HideSuggestion()
    {
        _hideTimer.Stop();
        _plan = null;
        Hide();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Belt and braces for the no-activate requirement across mouse clicks as well.
        PopupWindowStyles.MakeNonActivating(this);
    }

    private void PlaceBottomRight()
    {
        Rect workArea = SystemParameters.WorkArea;

        Left = Math.Max(workArea.Left + 8, workArea.Right - ActualWidth - 24);
        Top = Math.Max(workArea.Top + 8, workArea.Bottom - ActualHeight - 24);
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        CorrectionPlan? plan = _plan;
        HideSuggestion();

        if (plan is not null)
        {
            ApplyRequested?.Invoke(this, plan);
        }
    }

    private void OnIgnoreClick(object sender, RoutedEventArgs e) => HideSuggestion();
}
