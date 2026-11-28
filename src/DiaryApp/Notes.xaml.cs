using DiaryApp.Models;   // so NoteStorage, Note, Mood and NoteSearch can be found

namespace DiaryApp;

public partial class Notes : ContentPage
{
    // ---------- Fields: data the page keeps ----------

    private readonly NoteStorage _storage;     // the way into the notes folder
    private List<Note> _allNotes = new();      // every note, loaded once; searching filters this list

    // ---------- Constructor ----------

    // The app hands us the storage when it builds the page
    public Notes(NoteStorage storage)
    {
        _storage = storage;
        InitializeComponent();
    }

    // ---------- Page lifecycle ----------

    // Runs every time the page is shown (tab pages aren't rebuilt, so the loading goes here)
    // async void is allowed here because we may ask the user a question (the welcome box)
    protected override async void OnAppearing()
    {
        base.OnAppearing();   // always first

        // First launch: offer example notes, BEFORE loading, so the list sees them
        if (!FirstRun.IntroSeen)
        {
            if (_storage.LoadAll().Count == 0)
                await FirstRun.ShowWelcomeAsync(this, _storage);   // empty diary: offer the examples
            else
                FirstRun.MarkSeen();   // someone who already has notes doesn't need the question
        }

        // One read from disk, after any seeding, so it sees the saved notes
        _allNotes = _storage.LoadAll();
        ShowNotes("");   // an empty search shows everything, sorted
    }

    // ---------- Event handlers: things the user does ----------
// Runs when the user taps the add button (wired up in Notes.xaml)
private async void OnAddClicked(object? sender, EventArgs e)
{
    // Makes and SAVES a new note ("Untitled", or "Untitled 2" if that's taken) and hands it back
    var note = _storage.CreateNew();

    // Open it in the editor, plus a marker saying it's brand new
    await Shell.Current.GoToAsync($"NoteEdit?title={Uri.EscapeDataString(note.Title)}&isNew=true");
}

    // Runs every time the text in the search box changes
    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        // e.NewTextValue is what's in the box now; ?? "" turns null into an empty search
        ShowNotes(e.NewTextValue ?? "");
    }

    // Runs when the user taps a note in the list
    private async void OnNoteSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_selectMode)
        {
            DeleteSelectedButton.Text = $"Delete ({e.CurrentSelection.Count})";   // the live count of ticks
            return;                                                               // do not open the editor
        }
    // 1. Read the first selected item and treat it as a Note.
    //    "as Note" gives null if it isn't a Note, and FirstOrDefault gives null if the list is empty.
    var note = e.CurrentSelection.FirstOrDefault() as Note;

    // 2. Nothing selected? Do nothing. 
    if (note == null)
        return;

    // 3. Open the editor, passing the title in a parameter called "title".
    //    EscapeDataString makes spaces and symbols safe to put in the text (i.e. "Long run","27 mile run!!").
    await Shell.Current.GoToAsync($"NoteEdit?title={Uri.EscapeDataString(note.Title)}");

    // 4. Clear the selection, so tapping the same note again works
    NotesList.SelectedItem = null;
    
    }
    
    private bool _selectMode;

    // Turns select mode on or off. Everything that changes with the mode lives here, in one place.
    private void SetSelectMode(bool on)
    {
        // Untick everything BEFORE leaving Multiple mode, so no stale ticks carry over
        if (!on)
            NotesList.SelectedItems.Clear();

        _selectMode = on;
        NotesList.SelectionMode = on ? SelectionMode.Multiple : SelectionMode.Single;
        SelectButton.Text = on ? "Cancel" : "Select";
        DeleteSelectedButton.IsVisible = on;       // only shown while selecting
        DeleteSelectedButton.Text = "Delete (0)";  // nothing is ticked yet
    }

// The toolbar button: flip the mode
    private void OnSelectClicked(object? sender, EventArgs e) => SetSelectMode(!_selectMode);

    private async void OnDeleteSelectedClicked(object? sender, EventArgs e)
    {
        // ToList() takes a COPY: the selection changes when the list reloads, and we are about to reload it
        var chosen = NotesList.SelectedItems.OfType<Note>().ToList();
        if (chosen.Count == 0) return;

        string noun = chosen.Count == 1 ? "note" : "notes";   // "Delete 1 notes?" would look wrong
        bool sure = await DisplayAlertAsync(
            "Delete notes?",
            $"Delete {chosen.Count} {noun}? This cannot be undone.",
            "Delete", "Cancel");
        if (!sure) return;

        _storage.DeleteMany(chosen.Select(n => n.Title));

        SetSelectMode(false);              // back to normal tapping
        _allNotes = _storage.LoadAll();    // reload from disk, so the deleted notes disappear
        ShowNotes("");                     // if your search box has a name, use its Text here instead of ""
    }

    // ---------- Helpers ----------

    // Runs the search over the notes we already hold, and updates the list and the count
    private void ShowNotes(string query)
    {
        var results = NoteSearch.Find(_allNotes, query);
        NotesList.ItemsSource = results;                // the list shows these notes
        StatusLabel.Text = $"{results.Count} notes";    // the count matches what's shown
    }
}