# Honour-Stage-project-Real-
Honour Stage project (Real)
## Testing

### Approach

The app's logic (parsing notes, building file names, searching, saving and loading, resolving links, example
notes, and building and laying out the graph) lives in a plain .NET library, `DiaryApp.Core`. The phone app (`DiaryApp`) and the test project (`DiaryApp.Tests`) both use it.
Keeping the logic out of the Android project means the tests run on a laptop in about two seconds, with no
phone or emulator involved.

Tests are written with **xUnit**:

- `[Fact]` marks a test with one fixed input.
- `[Theory]` with `[InlineData(...)]` runs the same test once per row of inputs.
- Tests that write files use a **temporary folder** that is created for each test and deleted afterwards, so
  they never touch real notes.

For each feature, the expected answer is worked out **by hand first**, then the test is written, run, and
compared. If a test disagrees with the hand-worked answer, either the code or the reasoning has a bug.

### Running the tests

From the repository root:

```bash
# Run everything (builds only DiaryApp.Core and the tests, not the Android app)
dotnet test tests/DiaryApp.Tests

# Run one test class
dotnet test tests/DiaryApp.Tests --filter NoteSearchTests

# Run tests whose name contains some text
dotnet test tests/DiaryApp.Tests --filter "FullyQualifiedName~Numbers_Sort"
```

Running `dotnet test` from the repository root without the path also builds the Android app (about 30
seconds), so the path form above is used.

### Unit tests

#### File names (`FileNamesTests`)

Checks `FileNames.MakeSafe`, which turns a note title into a safe file name (spaces become dashes, forbidden
characters are removed, an empty result becomes `untitled`). The forbidden characters are a fixed list rather
than the operating system's own list, so behaviour is identical on Windows, Linux and Android.

| Input | Expected output |
|---|---|
| `Hill route` | `Hill-route` |
| `Run: hills/flat?` | `Run-hillsflat` |
| `a  b` (two spaces) | `a-b` |
| `???` | `untitled` |

#### Parsing (`NoteParserTests`)

Checks `NoteParser.Parse`, which reads the `[key:value]` tags and `[[links]]` from a note's text.

Input: `[exercise:run][date:2026-10-28][mood:happy] Great run today, see [[Hill route]].`

Expected: mood Happy, exercise `run`, date 28 October 2026, one link (`Hill route`), and the text with the tags
removed: `Great run today, see [[Hill route]].`

#### Searching and sorting (`NoteSearchTests`, 18 cases)

All filter tests use one fixed set of five notes, so the expected answers can be checked by hand:

| Title | Mood | Date |
|---|---|---|
| Hill route | Happy | 2026-10-28 |
| Flat route | Neutral | 2026-10-28 |
| Pool swim | Happy | 2026-10-27 |
| Sad day | Sad | 2026-10-27 |
| Hill sprint | Happy | 2026-10-26 |

| Area | What is checked |
|---|---|
| Sorting | Digits sort before letters, capitals are ignored (`2 miles`, `Apple`, `banana`, `zebra`). Numbers sort by value, so `Run 2` comes before `Run 10`. |
| Mood filter | Happy returns `Hill route`, `Hill sprint`, `Pool swim` (alphabetical). Counts per mood: Happy 3, Sad 1, Neutral 1. |
| Date filter | 28 Oct returns `Flat route`, `Hill route`. A date with no notes returns an empty list. |
| Combined filters | Text plus date, and text plus mood plus date, return only notes passing **all** filters. Text `pool` with mood Sad returns nothing, proving the filters combine with AND, not OR. |
| Blank search | An empty search, or one containing only spaces, returns every note. |
| Text search | `route` finds 2, `HILL` finds 1 (case does not matter), `zzz` finds 0 and returns an empty list (never null). |
| Sorted results | Search results are also sorted (`Route 2` before `Route 10`). |

#### Storage (`NoteStorageTests`)

Saves a note to a temporary folder, loads it back, and checks the title, mood, date and links survive. Also
checks the file is created with the safe name (`Hill-route.md`).

#### Drafts (`NoteStorageDraftTests`)

Unsaved edits are kept as `.draft` files so a crash or flat battery does not lose them.

- No draft: `HasDraft` is false and `LoadDraft` returns nothing.
- Saving a draft does **not** change the real note, and the draft does not appear in the list of notes.
- A draft stored under the original title keeps the edited title inside it.
- Deleting a draft removes it, and deleting twice does not fail.
- Saving over an existing note replaces it and leaves no temporary file behind (the safe-write step).

#### Creating notes (`NoteStorageCreateTests`)

Checks `UniqueTitle` and `CreateNew`, used by the add-note button, and `OpenOrCreate`, used when a link is tapped.

- A free title is returned unchanged; `Untitled` becomes `Untitled 2`, then `Untitled 3`.
- Titles that map to the same file name (`my note` and `my-note`) count as taken.
- A blank base title falls back to `Untitled`.
- `CreateNew` saves a new empty note with a neutral mood, and calling it twice gives two different notes.
- `OpenOrCreate` with a title that has no note creates it (trimmed, file exists, reports `created = true`).
- `OpenOrCreate` with an existing title in different capitals returns the real note and creates nothing
  (the number of files is the same before and after).

#### Links (`NoteLinkTests`)

Links are written `[[Title]]` or `[[Title|display text]]`. The part before the `|` is the note's title. The
`|` cannot be part of a title because it is not allowed in file names.

`NoteLinks.ParseLink` strips the brackets and splits the title from the display text:

| Input | Title | Display text |
|---|---|---|
| `[[Run 5]]` | `Run 5` | none |
| `[[ Run 5 ]]` | `Run 5` | none |
| `[[Run 5\|my 5k]]` | `Run 5` | `my 5k` |
| `[[  Run 5  \|   my 5k   ]]` | `Run 5` | `my 5k` |

`NoteLinks.Resolve` finds the note a link points to:

- `run 5` (with spaces round it) finds `Run 5`: capitals and spaces are ignored.
- `Swim` with no such note returns nothing (null), not a crash.

#### Renaming and links (`UpdateLinksAfterRename`, 7 tests)

When a note is renamed, `[[Old]]` is rewritten to `[[New]]` in every other note. Each test saves notes to a
temporary folder, runs the rename, then loads the note back from disk.

| Test | What is checked |
|---|---|
| Keeps alias | `[[Run 5\|my 5k]]` becomes `[[Run 6\|my 5k]]` |
| Ignores capitals and spaces | `[[ run 5 ]]` becomes `[[Run 6]]` |
| Leaves other links alone | `[[Swim]]` is unchanged in the same note |
| Does not match longer titles | `[[Run 50]]` is not changed when renaming `Run 5` |
| Returns the count | Two notes mention it, one does not: returns 2 |
| No mentions | Returns 0 |
| Does not rewrite unchanged notes | The file's last-modified time is the same afterwards (nothing was saved) |

#### Example notes (`ExampleNotesTests`)

On a first launch with an empty diary the app offers eight example notes (so the graph has something to show).
Every example title starts with a fixed prefix (`Eg `), so the examples can be removed later without ever
touching a note the user wrote.

| Test | What is checked |
|---|---|
| Seed into an empty folder | Eight notes are added and eight are on disk |
| Seed twice | The second call adds 0 and there are still eight (nothing is duplicated) |
| Title already taken | A real note with an example's title is skipped and keeps its own text |
| Remove examples | Only the eight examples go; a real note called `Gym` survives |
| Nothing to remove | Returns 0 and leaves real notes alone |
| Links inside the examples | Every `[[link]]` in the examples resolves to another example note (this catches a mistyped title or prefix) |

#### Graph data (`GraphBuilderTests`)

Checks `GraphBuilder`, which decides what is in the graph (not where it goes).

- **Overview:** one node per mood, in the order the moods are declared, even when a mood has no notes; each node
  holds its note count; there are no lines, because a note only has one mood.
- **Mood view:** the hub, its notes, and notes linked from them as outer nodes. A missing link is ignored and
  never creates a note; a note linked from two places is still one node; links between notes of the same mood
  work; capitals and `|alias` text in a link are handled; a note linking to itself is ignored; links are followed
  one level only; two notes that link to each other make one line, not two.
- **Exercise names** (`ExerciseKey`): `Run`, `RUN` and ` run ` count as the same exercise.

#### Graph layout (`GraphLayoutTests`, `GraphLayoutMoodViewTests`)

Checks `GraphLayout`, which works out positions and sizes from plain numbers, so no phone is needed.

| Test | What is checked |
|---|---|
| Overview slots | The moods are spaced evenly across the width, centred vertically |
| Overview sizes | The busiest mood is the biggest; an empty mood gets the smallest size; no circle is bigger than its slot |
| Not measured yet | A width or height of 0 changes nothing and does not crash |
| Hub in the centre | In the mood view the hub is at the middle of the screen |
| Stays on screen | Every circle, whole, fits inside the screen, with and without linked outer notes |
| Ring spacing | Every note on the ring is the same distance from the hub |
| Outer notes | A linked note sits further out than the ring |

#### Tapping (`GraphHitTests`)

Checks `GraphLayout.FindNodeAt`, which says which circle is under a finger.

| Test | What is checked |
|---|---|
| Centre of a node | Returns that node |
| Empty space | Returns nothing (null) |
| The edge | One unit inside the circle is a hit; one unit outside is a miss |
| Overlap | When circles overlap, the one whose centre is nearest the tap wins |

#### Bubble size (`GraphScaleTests`)

The layout takes a size setting (`nodeScale`, 1 means as designed). It is kept between 0.5 and 1.6 so a bad
value can never push a circle off the screen.

| Test | What is checked |
|---|---|
| Bigger setting | A scale of 1.5 gives a bigger busiest circle than 1 |
| Too big | A scale of 5 gives the same sizes as 1.6 |
| Too small | A scale of 0.1 gives the same sizes as 0.5, and circles never vanish |
| Mood view hub | The hub is bigger at 1.6 than at 1 |
| Largest setting, mood view | At 1.6 every circle still fits on a 400 x 800 screen |

### Worked example: red, then green

The first parser test failed on its first run, which was expected because the `exercise` and `date` cases had
not been written yet:

```
Expected: "run"
Actual:   "Unassigned"
```

After implementing those two cases, the same test passed. A test stops at its first failing check, so fixing
one check revealed the next.

### Results

| Date | Tests run | Passed | Failed |
|---|---|---|---|
| 29 Oct 2026 | 24 | 24 | 0 |
| 1 Nov 2026 | 36 | 36 | 0 |
| 9 Nov 2026 (links added) | 43 | 43 | 0 |
| 9 Nov 2026 (link renaming added) | 50 | 50 | 0 |
| 13 Nov 2026 (graph data and layout added) | 72 | 72 | 0 |
| 23 Nov 2026 (example notes, tap detection, mood view layout and bubble size added) | 98 | 98 | 0 |

### Manual tests on a phone

The app is installed over USB (`./run.sh`, which builds, installs and launches it) and checked by hand.

| Test | Steps | Expected | Result |
|---|---|---|---|
| Live search | Type `hill`; type `POOL`; clear the box | 2 notes; 1 note; all 5 back, sorted | Passed |
| Open a note | Tap a note in the list | Editor opens with title, mood, date, exercise and text filled in | Passed |
| Save an edit | Change text and mood, tap Save | Returns to the list; reopening shows the change; still there after closing the app | Passed |
| Rename | Change a title and save | One note remains (no duplicate) | Passed |
| Rename onto an existing title | Rename a note to the title of another note | Both notes survive; the renamed one gets a number added (for example `Run 5 2`) | Passed |
| Blank title | Clear the title, tap Save | Pop-up asks for a title; nothing is saved | Passed |
| Draft written | Type in a note and wait two seconds | A `.md.draft` file appears beside the note (seen with `ls` on the phone's notes folder) | Passed |
| Draft recovery | Type, wait two seconds, then `adb shell am force-stop <app id>`; reopen the note | "Unsaved changes found" pop-up offers the draft or the saved version | Passed |
| Add note | Tap the "+" button | A new "Untitled" note opens; going straight back leaves no empty note | Passed |
| Links list | Type `[[Swim]]` in a note | The link appears in the list under the editor | Passed |
| Tap an existing link | Tap a link to a note that exists | That note opens | Passed |
| Tap a missing link | Tap `[[Swim]]` when no such note exists | A "Swim was created" message, then a new note opens and stays in the list | Passed |
| Add link panel | Tap "Add link", type part of a title, tap a result | The list filters as you type; `[[Title]]` is inserted at the cursor | Passed |
| Rename updates links | Rename a note that other notes link to | The links in those notes now use the new title, and keep any display text | Passed |
| First launch welcome | Clear the app's data (`adb shell pm clear <app id>`), open the app | A "Welcome" box offers example notes; it does not appear again on the next launch | Passed |
| Load example notes | Tap "Load examples" in the welcome box | Eight notes appear in the list and on the Graph tab | Passed |
| Graph overview | Open the Graph tab | Three mood circles, each labelled with its note count | Passed |
| Graph mood view | Tap the Happy circle | The Happy hub in the middle, its notes round it, lines to linked notes | Passed |
| Links across moods | Look at the Happy view | Notes from other moods that Happy notes link to appear further out, in their own mood colour | Passed |

### Known gaps

- `NoteLinks.FindLinks` (the method that lists the links in a note's text) has no test of its own yet; it is only
  used inside the example-notes link test.
- Links match on the title ignoring capitals and spaces only. `[[run-5]]` does not find a note called `Run 5`,
  even though both give the same file name.
- Screen layout and navigation are only checked by hand; there are no automated user interface tests.
- Behaviour on Android's text sorting (the numeric ordering) was checked on the laptop; it should be spot-checked on
  the phone.
- On the Graph, the Back button, tapping a note to open it, and rotating the phone have not been checked on the
  phone yet, and neither has the rename fix on the phone (the call that updates links after a rename is now
  enabled in the editor; before that the unit tests passed but the editor never called it).
- The Graph cannot be moved or zoomed yet (panning and pinch are planned).
- The bubble size is built into the layout and unit tested, but there is no setting for it yet: the Settings
  page is still empty.
- There is no way to delete a note in the app yet, so the "remove example notes" method has no button.
- The example-notes tests create a temporary folder each but do not delete them afterwards.

Coded by marksmith[run.sh](run.sh)