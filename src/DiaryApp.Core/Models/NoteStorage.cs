using System.Text.RegularExpressions;   // used by UpdateLinksAfterRename

namespace DiaryApp.Models;

/// <summary>
/// Reads and writes notes as .md files in one folder.
/// Unsaved edits are kept as ".draft" files next to the real note, so a crash or a dead battery
/// never loses what the user typed.
/// </summary>
public class NoteStorage
{
    // ---------- Constants ----------

    // Every example note's title starts with this, so RemoveExamples can find them without
    // ever touching a note the user wrote. Short, because it shows on the graph labels.
    public const string ExamplePrefix = "Eg ";

    // ---------- Fields and constructor ----------

    private readonly string _folder;

    // The caller decides the folder: tests use a temp one, the phone app uses its private one
    public NoteStorage(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(_folder);   // does nothing if it already exists
    }

    // ---------- Paths ----------

    // The ONE place a title turns into a path. Saving and link lookups both use it,
    // so [[Hill route]] and Hill-route.md always agree.
    private string PathFor(string title) =>
        Path.Combine(_folder, FileNames.MakeSafe(title) + ".md");

    // A draft sits beside the real file with ".draft" added: "Hill-route.md.draft".
    // LoadAll only looks for "*.md", so drafts never appear in the list of notes.
    private string DraftPathFor(string title) => PathFor(title) + ".draft";

    // ---------- Safe writing ----------

    // Writes to a temporary file first, then swaps it into place in one step.
    // If the battery dies mid-write, the old file is still intact (only a stray .tmp is left behind).
    private static void WriteAtomically(string path, string text)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, path, overwrite: true);
    }

    // ---------- Reading ----------

    // If a file has no [title:] tag, Parse falls back to the file name we pass in here
    private static Note ReadFile(string path) =>
        NoteParser.Parse(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));

    // Finds a note by its title, or returns null if there isn't one
    public Note? Load(string title)
    {
        string path = PathFor(title);
        return File.Exists(path) ? ReadFile(path) : null;
    }

    public List<Note> LoadAll()
    {
        var notes = new List<Note>();
        foreach (string path in Directory.GetFiles(_folder, "*.md"))
            notes.Add(ReadFile(path));
        return notes;
    }

    // ---------- Saving and deleting ----------

    // Overwrites silently. Callers that RENAME a note must check TitleIsTaken first
    // (the editor's CommitNote does), because "my note" and "my-note" are the same file.
    public void Save(Note note)
    {
        WriteAtomically(PathFor(note.Title), NoteWriter.ToFileText(note));
    }

    // Returns true if a file was deleted, false if there was nothing to delete
    public bool Delete(string title)
    {
        string path = PathFor(title);
        if (!File.Exists(path)) return false;
        File.Delete(path);
        return true;
    }
    
    // Deletes every note in the list, and any draft each one has.
    // Returns how many notes were really deleted (a title that does not exist counts as 0).
    public int DeleteMany(IEnumerable<string> titles)
    {
        int deleted = 0;
        foreach (string title in titles)
        {
            if (Delete(title) == true) deleted ++;
            DeleteDraft(title);
        }
        return deleted;
    }

    // ---------- Titles ----------

    // True if a note file already exists for this title.
    // Uses PathFor, so "my note" and "my-note" count as the same file.
    public bool TitleIsTaken(string title) => File.Exists(PathFor(title));

    // Returns baseTitle if no note has that file name yet; otherwise "baseTitle 2", "baseTitle 3", ...
    public string UniqueTitle(string baseTitle)
    {
        // A blank base title would produce a confusing file name, so use a sensible default
        if (string.IsNullOrWhiteSpace(baseTitle))
            baseTitle = "Untitled";

        string candidate = baseTitle;
        int counter = 2;

        // PathFor uses MakeSafe, so "my note" and "my-note" count as the same file
        while (File.Exists(PathFor(candidate)))
        {
            candidate = $"{baseTitle} {counter}";   // try the next number
            counter++;
        }

        return candidate;
    }

    // ---------- Creating notes ----------

    // Makes a new, empty note with a unique title, SAVES it, and returns it.
    // Mood and date start at the Note defaults (neutral, today).
    public Note CreateNew(string baseTitle = "Untitled", string exercise = "Unassigned")
    {
        var note = new Note
        {
            Title = UniqueTitle(baseTitle),
            Exercise = exercise,
            NoteText = ""
        };

        Save(note);
        return note;
    }

    // Returns the note, and whether it had to be created (used when a [[link]] is tapped).
    public (Note note, bool created) OpenOrCreate(string title)
    {
        // Trim once and reuse it, so "  Swim " becomes "Swim" everywhere below.
        string trimmed = (title ?? "").Trim();

        // Look through every saved note for a match (ignores capitals).
        var existing = NoteLinks.Resolve(trimmed, LoadAll());

        // Found it: hand it back, and say nothing was created.
        if (existing is not null)
            return (existing, false);

        // Not found: create it. CreateNew picks a free name and saves the file.
        return (CreateNew(trimmed), true);
    }

    // ---------- Links ----------

    // When a note is renamed, rewrite [[Old]] to [[New]] in every other note.
    // Returns how many notes were changed.
    public int UpdateLinksAfterRename(string oldTitle, string newTitle)
    {
        string oldTrimmed = (oldTitle ?? "").Trim();
        string newTrimmed = (newTitle ?? "").Trim();

        // Nothing to do if there is no old title, or only the capitals changed.
        if (oldTrimmed.Length == 0 || string.Equals(oldTrimmed, newTrimmed, StringComparison.OrdinalIgnoreCase))
            return 0;

        // Built once, because it only depends on the old title.
        // Matches [[Old]], [[ old ]] and [[Old|any alias]] (group 1 is the "|alias" part, if there is one).
        // Regex.Escape stops characters like "." or "(" in a title being treated as pattern rules.
        string pattern = @"\[\[\s*" + Regex.Escape(oldTrimmed) + @"\s*(\|[^\]]*)?\]\]";

        int changedCount = 0;

        foreach (var note in LoadAll())
        {
            // Skip the renamed note itself: the editor page holds the live copy of it,
            // and rewriting its file here would be overwritten by the editor's next save.
            if (FileNames.MakeSafe(note.Title) == FileNames.MakeSafe(newTrimmed))
                continue;

            string text = note.NoteText ?? "";

            // A function (m => ...) is used instead of a replacement string so a "$" in a
            // title can't be misread. m.Groups[1].Value keeps the alias, or is "" without one.
            string updated = Regex.Replace(
                text,
                pattern,
                m => "[[" + newTrimmed + m.Groups[1].Value + "]]",
                RegexOptions.IgnoreCase);

            // Only touch the file if something really changed.
            if (updated != text)
            {
                note.NoteText = updated;
                Save(note);
                changedCount++;
            }
        }

        return changedCount;
    }

    // ---------- Drafts ----------

    // Saves unsaved edits. The draft is filed under the title the note had when editing STARTED
    // (forTitle), even if the user has since typed a new title. The new title is stored inside it.
    // This never touches the real note.
    public void SaveDraft(string forTitle, Note note) =>
        WriteAtomically(DraftPathFor(forTitle), NoteWriter.ToFileText(note));

    public bool HasDraft(string title) => File.Exists(DraftPathFor(title));

    // Returns the draft, or null if there isn't one
    public Note? LoadDraft(string title)
    {
        string path = DraftPathFor(title);
        return File.Exists(path) ? NoteParser.Parse(title, File.ReadAllText(path)) : null;
    }

    // When the draft was last written (null if there is no draft), for showing to the user
    public DateTime? DraftSavedAt(string title)
    {
        string path = DraftPathFor(title);
        return File.Exists(path) ? File.GetLastWriteTime(path) : null;
    }

    public void DeleteDraft(string title)
    {
        // File.Delete does nothing if the file doesn't exist, so no check is needed
        File.Delete(DraftPathFor(title));
    }

    // ---------- Example notes (first-run tutorial) ----------

    // Saves the example notes, skipping any title that already exists, so pressing
    // "load examples" twice adds nothing the second time. Returns how many were added.
    public int SeedExamples()
    {
        int added = 0;
        foreach (var note in SampleNotes())
        {
            if (TitleIsTaken(note.Title)) continue;   // already seeded: leave it alone
            Save(note);
            added++;
        }
        return added;
    }

    // Deletes only the example notes (titles starting with ExamplePrefix). Returns how many were removed.
    public int RemoveExamples()
    {
        int removed = 0;
        foreach (var note in LoadAll())   // LoadAll gives a new list, so deleting files while looping is safe
        {
            // Ordinal: compare the letters exactly, never by the phone's language rules
            if (!note.Title.StartsWith(ExamplePrefix, StringComparison.OrdinalIgnoreCase)) continue;

            if (Delete(note.Title)) removed++;   // only count files that really went
        }
        return removed;
    }

    // The example data. Each title and each [[link]] uses ExamplePrefix, so they always match.
    // The $"..." strings let {ExamplePrefix} be dropped into the text.
    private static List<Note> SampleNotes() => new()
    {
        // Happy (4 notes)
        new Note { Title = ExamplePrefix + "Hill route",  Mood = Mood.Happy,   Exercise = "Walk", Date = new DateOnly(2026, 10, 28), NoteText = $"Lovely views. Tried a [[{ExamplePrefix}Hill sprint]] after." },
        new Note { Title = ExamplePrefix + "Hill sprint", Mood = Mood.Happy,   Exercise = "Run",  Date = new DateOnly(2026, 10, 26), NoteText = $"Short and sharp, see [[{ExamplePrefix}Hill route]]." },
        new Note { Title = ExamplePrefix + "Pool swim",   Mood = Mood.Happy,   Exercise = "Swim", Date = new DateOnly(2026, 10, 27), NoteText = $"Felt great, then an easy [[{ExamplePrefix}Flat route]]." },
        new Note { Title = ExamplePrefix + "Run 5",       Mood = Mood.Happy,   Exercise = "Run",  Date = new DateOnly(2026, 10, 29), NoteText = $"Beat my time, see [[{ExamplePrefix}Run 3]]." },

        // Neutral (2 notes)
        new Note { Title = ExamplePrefix + "Flat route",  Mood = Mood.Neutral, Exercise = "Run",  Date = new DateOnly(2026, 10, 28), NoteText = "Easy pace, nothing special." },
        new Note { Title = ExamplePrefix + "Gym",         Mood = Mood.Neutral, Exercise = "Gym",  Date = new DateOnly(2026, 10, 25), NoteText = $"Legs day, then a [[{ExamplePrefix}Sad day]]." },

        // Sad (2 notes)
        new Note { Title = ExamplePrefix + "Sad day",     Mood = Mood.Sad,     Exercise = "Walk", Date = new DateOnly(2026, 10, 27), NoteText = "Rain. Cut it short." },
        new Note { Title = ExamplePrefix + "Run 3",       Mood = Mood.Sad,     Exercise = "Run",  Date = new DateOnly(2026, 10, 24), NoteText = $"Heavy legs, linked to [[{ExamplePrefix}Gym]] and [[{ExamplePrefix}Hill route]]." },
    };
}