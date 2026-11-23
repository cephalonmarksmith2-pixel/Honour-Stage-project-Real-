using DiaryApp.Models;   // NoteStorage lives here
namespace DiaryApp;

public static class FirstRun
{
    private const string Key = "intro_seen";

    // A missing key gives the default (false), so a fresh install counts as "not seen"
    public static bool IntroSeen => Preferences.Default.Get(Key, false);

    // One-line methods: no async, because saving a preference is instant
    public static void MarkSeen() => Preferences.Default.Set(Key, true);
    public static void Reset()    => Preferences.Default.Set(Key, false);   // for the Settings "show tutorial" button
	// Asks the welcome question once, on a fresh install with an empty diary.
	// Safe to call from any page: after the first time, IntroSeen is true and it returns immediately.
	public static async Task RunIfFirstLaunchAsync(Page page, NoteStorage storage)
	{
    	if (IntroSeen) return;

    	if (storage.LoadAll().Count == 0)
        await ShowWelcomeAsync(page, storage);   // empty diary: offer the examples
    	else
        MarkSeen();                              // existing user: no question
	}
    // One shared method, so the first launch and the Settings button behave identically.
    // Any page can pass "this", because Page has DisplayAlertAsync.
    public static async Task ShowWelcomeAsync(Page page, NoteStorage storage)
    {
        // Returns true if the first button ("Load examples") was pressed, false for the second
        bool wantsExamples = await page.DisplayAlertAsync(
            "Welcome",
            "Would you like some example notes so you can explore the graph?",
            "Load examples",
            "Start empty");

        if (wantsExamples)
            storage.SeedExamples();

        // Whichever button they pressed, or they would be asked again on every launch
        MarkSeen();
    }

    // Offered at the end of the tutorial, and reusable from a Settings button
    public static async Task OfferRemoveExamplesAsync(Page page, NoteStorage storage)
    {
        bool remove = await page.DisplayAlertAsync(
            "Remove examples?",
            "Delete the example notes now? Your own notes are not Removed.",
            "Remove",
            "Keep");

        if (remove)
        {
            int count = storage.RemoveExamples();
            await page.DisplayAlertAsync("Done", $"Removed {count} example notes.", "OK");
        }
    }
}