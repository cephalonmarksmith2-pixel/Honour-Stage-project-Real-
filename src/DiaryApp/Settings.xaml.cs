using DiaryApp.Models;

namespace DiaryApp;

public partial class Settings : ContentPage
{
    // ---------- Fields ----------

    private readonly NoteStorage _storage;
    private readonly BubblePreviewDrawable _preview = new();   // draws the example bubbles
    private bool _isLoading;   // true while we set the sliders from code, so that does not count as the user moving them

    // ---------- Constructor ----------

    public Settings(NoteStorage storage)
    {
        _storage = storage;
        InitializeComponent();
        PreviewView.Drawable = _preview;   // hand the drawing surface its drawable
    }

    // ---------- Page lifecycle ----------

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ShowSavedValues();
    }

    // ---------- Tutorial and example notes ----------

    private async void OnLoadExamplesClicked(object? sender, EventArgs e)
    {
        int added = _storage.SeedExamples();
        await DisplayAlertAsync("Examples", $"Added {added} example notes.", "OK");
    }

    private async void OnRemoveExamplesClicked(object? sender, EventArgs e)
    {
        await FirstRun.OfferRemoveExamplesAsync(this, _storage);
    }

    private async void OnShowTutorialClicked(object? sender, EventArgs e)
    {
        await FirstRun.ShowWelcomeAsync(this, _storage);
    }

    // ---------- Graph sliders ----------

    private void OnScaleChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_isLoading) return;

        // Math.Round gives a double (e.NewValue is one), but the setting is a float, so convert it
        AppSettings.GraphScale = (float)Math.Round(e.NewValue, 1);
        UpdatePreview();
    }

    private void OnTextScaleChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_isLoading) return;

        AppSettings.GraphTextScale = (float)Math.Round(e.NewValue, 1);
        UpdatePreview();
    }

    private void OnResetClicked(object? sender, EventArgs e)
    {
        AppSettings.GraphScale = AppSettings.DefaultScale;
        AppSettings.GraphTextScale = AppSettings.DefaultTextScale;
        ShowSavedValues();   // move the sliders back and redraw the example
    }

    // ---------- Helpers ----------

    // Puts the saved settings into the sliders, then redraws the example
    private void ShowSavedValues()
    {
        _isLoading = true;   // setting Value from code would otherwise run the handlers above
        ScaleSlider.Value = AppSettings.GraphScale;
        TextScaleSlider.Value = AppSettings.GraphTextScale;
        _isLoading = false;

        UpdatePreview();
    }

    // Redraws the example and the two labels from the saved settings (the one source of truth)
    private void UpdatePreview()
    {
        _preview.Scale = AppSettings.GraphScale;
        _preview.TextScale = AppSettings.GraphTextScale;
        PreviewView.Invalidate();   // without this the example would not repaint

        ScaleLabel.Text = $"Bubble size: {AppSettings.GraphScale:0.0}";
        TextScaleLabel.Text = $"Text size: {AppSettings.GraphTextScale:0.0}";
    }
}