namespace DiaryApp;

// The user's settings, saved on the phone with Preferences. Lives in the app project (not Core)
// because Preferences is a MAUI type.
public static class AppSettings
{
    // ---------- Bubble size ----------

    private const string ScaleKey = "graph_scale";
    public const float DefaultScale = 1f;

    // Get(key, default): a missing key gives the default, so a new install starts at 1
    public static float GraphScale
    {
        get => Preferences.Default.Get(ScaleKey, DefaultScale);
        set => Preferences.Default.Set(ScaleKey, value);
    }

    // ---------- Text size on the graph ----------

    private const string TextScaleKey = "graph_text_scale";
    public const float DefaultTextScale = 1f;

    public static float GraphTextScale
    {
        get => Preferences.Default.Get(TextScaleKey, DefaultTextScale);
        set => Preferences.Default.Set(TextScaleKey, value);
    }
}