using DiaryApp.Models;
using Xunit;

// Tests for the first-run example notes: SeedExamples and RemoveExamples in NoteStorage.
public class ExampleNotesTests
{
    // A fresh, empty folder for every test, so tests never affect each other
    private static NoteStorage NewStorage() =>
        new(Path.Combine(Path.GetTempPath(), "diary-test-" + Guid.NewGuid()));

    // ---------- SeedExamples ----------

    [Fact]
    public void SeedExamples_EmptyFolder_AddsEight()
    {
        var storage = NewStorage();

        int added = storage.SeedExamples();

        Assert.Equal(8, added);                       // the method says it added eight...
        Assert.Equal(8, storage.LoadAll().Count);     // ...and eight are on disk
    }

    [Fact]
    public void SeedExamples_SecondCall_AddsNothing()
    {
        var storage = NewStorage();
        storage.SeedExamples();                       // first call fills the folder

        int secondTime = storage.SeedExamples();      // a separate variable, so the two results can't be mixed up

        Assert.Equal(0, secondTime);                  // every title is taken, so everything is skipped
        Assert.Equal(8, storage.LoadAll().Count);     // still eight: no duplicates were made
    }

    [Fact]
    public void SeedExamples_DoesNotTouchARealNoteWithTheSameTitleAsAnExample()
    {
        var storage = NewStorage();

        // A note that already owns one of the example titles, with text that is clearly not the example's.
        // ExamplePrefix already ends in a space, so no extra space is added here.
        string title = NoteStorage.ExamplePrefix + "Gym";
        storage.Save(new Note { Title = title, NoteText = "mine" });

        int added = storage.SeedExamples();

        Assert.Equal(7, added);                                   // the Gym example was skipped
        Assert.Equal(8, storage.LoadAll().Count);                 // 7 new + the 1 that was already there
        Assert.Equal("mine", storage.Load(title)!.NoteText);      // the existing note was not overwritten
    }

    // ---------- RemoveExamples ----------

    [Fact]
    public void RemoveExamples_LeavesRealNotesAlone()
    {
        var storage = NewStorage();
        storage.SeedExamples();
        storage.CreateNew("Gym", "Run");              // a "real" note: no prefix, so it must survive

        int removed = storage.RemoveExamples();

        Assert.Equal(8, removed);                     // all eight examples went
        var remaining = storage.LoadAll();
        Assert.Single(remaining);                     // exactly one note is left...
        Assert.Equal("Gym", remaining[0].Title);      // ...and it is the correct one
    }

    [Fact]
    public void RemoveExamples_NothingToRemove_ReturnsZero()
    {
        var storage = NewStorage();
        storage.CreateNew("Gym", "Run");

        int removed = storage.RemoveExamples();

        Assert.Equal(0, removed);
        Assert.Single(storage.LoadAll());
    }

    // ---------- Links inside the examples ----------

    [Fact]
    public void EveryLinkInTheExamplesPointsAtAnExampleNote()
    {
        // This test would have caught the missing $ in the sample strings earlier,
        // when the text really said [[{ExamplePrefix}Hill sprint]].
        var storage = NewStorage();
        storage.SeedExamples();
        var all = storage.LoadAll();

        int linksChecked = 0;

        foreach (var note in all)
        {
            foreach (string link in NoteLinks.FindLinks(note.NoteText ?? ""))
            {
                string target = NoteLinks.ParseLink(link).Title;   // "[[Gym|alias]]" becomes "Gym"
                var resolved = NoteLinks.Resolve(target, all);

                // The message names the broken link, so a failure says exactly what to fix
                Assert.True(resolved is not null,
                    $"Broken link [[{target}]] in \"{note.Title}\"");
                Assert.StartsWith(NoteStorage.ExamplePrefix, resolved!.Title);   // examples only link to examples

                linksChecked++;
            }
        }

        // Guards against a test that passes only because it found no links at all
        Assert.True(linksChecked > 0, "No links were found, so nothing was checked");
    }
}