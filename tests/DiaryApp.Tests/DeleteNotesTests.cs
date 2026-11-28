using DiaryApp.Models;
using Xunit;

namespace DiaryApp.Tests;

// Tests for deleting one or several notes (NoteStorage.DeleteMany)
public class DeleteNotesTests
{
    // An empty folder for every test
    private static NoteStorage NewStorage() =>
        new(Path.Combine(Path.GetTempPath(), "diary-test-" + Guid.NewGuid()));

    [Fact]
    public void DeleteMany_RemovesOnlyTheChosenNotes()
    {
        var storage = NewStorage();
        storage.CreateNew("A"); storage.CreateNew("B"); storage.CreateNew("C");

        int deleted = storage.DeleteMany(new[] { "A", "C" });

        Assert.Equal(2, deleted);
        Assert.Equal("B", Assert.Single(storage.LoadAll()).Title);   // only B is left
    }

    [Fact]
    public void DeleteMany_TitlesThatDoNotExist_ReturnsZeroAndKeepsEverything()
    {
        var storage = NewStorage();
        storage.CreateNew("A"); storage.CreateNew("B");

        int deleted = storage.DeleteMany(new[] { "D", "C" });   // neither exists

        Assert.Equal(0, deleted);
        Assert.Equal(2, storage.LoadAll().Count);               // both notes are still there
    }

    [Fact]
    public void DeleteMany_AlsoDeletesTheDraft()
    {
        var storage = NewStorage();
        var note = storage.CreateNew("A");
        storage.SaveDraft("A", note);                           // SaveDraft needs the title AND the note
        Assert.True(storage.HasDraft("A"));                     // proves the draft really exists first

        int deleted = storage.DeleteMany(new[] { "A" });

        Assert.Equal(1, deleted);
        Assert.False(storage.HasDraft("A"));
    }

    [Fact]
    public void DeleteMany_EmptyFolder_ReturnsZero()
    {
        var storage = NewStorage();

        int deleted = storage.DeleteMany(new[] { "A" });

        Assert.Equal(0, deleted);
    }
}