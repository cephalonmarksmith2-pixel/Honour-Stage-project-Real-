using DiaryApp.Models;
using Xunit;

// Tests for GraphLayout.ApplyMoodView: the hub in the centre, notes on a ring, linked notes further out.
public class GraphLayoutMoodViewTests
{
    // A phone-shaped screen, in the same units the layout uses
    private const float W = 400f, H = 800f;

    // ---------- Helpers: build the data the layout works on ----------

    // The Happy hub with three notes on its ring and nothing linked further out
    private static GraphData HappyView()
    {
        var notes = new List<Note>
        {
            new Note { Title = "A", Mood = Mood.Happy },
            new Note { Title = "B", Mood = Mood.Happy },
            new Note { Title = "C", Mood = Mood.Happy },
        };
        return GraphBuilder.BuildMoodView(notes, Mood.Happy);
    }

    // The same, plus a Sad note "D" that "A" links to, so an OUTER node exists too
    private static GraphData HappyViewWithOuterNote()
    {
        var notes = new List<Note>
        {
            new Note { Title = "A", Mood = Mood.Happy, NoteText = "see [[D]]" },
            new Note { Title = "B", Mood = Mood.Happy },
            new Note { Title = "C", Mood = Mood.Happy },
            new Note { Title = "D", Mood = Mood.Sad },
        };
        return GraphBuilder.BuildMoodView(notes, Mood.Happy);
    }

    // The straight-line distance between the centres of two nodes
    private static float Distance(GraphNode a, GraphNode b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    // ---------- Tests ----------

    [Fact]
    public void ApplyMoodView_HubIsInTheCentre()
    {
        var data = HappyView();

        GraphLayout.ApplyMoodView(data, W, H);

        var hub = data.Nodes.First(n => n.Kind == GraphNodeKind.Mood);
        Assert.Equal(200.0, hub.X, 2);   // 2 = decimal places, because floats are not exact
        Assert.Equal(400.0, hub.Y, 2);
    }

    [Fact]
    public void ApplyMoodView_EveryNodeStaysOnScreen()
    {
        // Both pictures are checked: one with only ring notes, one with an outer note as well
        var views = new[] { HappyView(), HappyViewWithOuterNote() };

        foreach (var data in views)
        {
            GraphLayout.ApplyMoodView(data, W, H);

            foreach (var node in data.Nodes)
            {
                // The whole circle must fit, not just its centre. A tiny tolerance absorbs float rounding.
                // The message names the node, so a failure says which circle is off screen.
                Assert.True(node.X - node.Radius >= -0.01f, $"{node.Id} leaves the left edge");
                Assert.True(node.X + node.Radius <= W + 0.01f, $"{node.Id} leaves the right edge");
                Assert.True(node.Y - node.Radius >= -0.01f, $"{node.Id} leaves the top edge");
                Assert.True(node.Y + node.Radius <= H + 0.01f, $"{node.Id} leaves the bottom edge");
            }
        }
    }

    [Fact]
    public void ApplyMoodView_RingNotesAreAllTheSameDistanceFromTheHub()
    {
        var data = HappyView();

        GraphLayout.ApplyMoodView(data, W, H);

        var hub = data.Nodes.First(n => n.Kind == GraphNodeKind.Mood);
        var ring = data.Nodes.Where(n => n.ParentId == hub.Id).ToList();

        Assert.Equal(3, ring.Count);   // guards against passing only because the ring was empty

        float first = Distance(ring[0], hub);
        foreach (var note in ring)
            Assert.Equal(first, Distance(note, hub), 2);   // all match the first one
    }

    [Fact]
    public void ApplyMoodView_OuterNotesAreFurtherOutThanRingNotes()
    {
        var data = HappyViewWithOuterNote();

        GraphLayout.ApplyMoodView(data, W, H);

        var hub = data.Nodes.First(n => n.Kind == GraphNodeKind.Mood);
        var ring = data.Nodes.Where(n => n.ParentId == hub.Id).ToList();
        var outer = data.Nodes.Where(n => n != hub && n.ParentId != hub.Id).ToList();

        Assert.Single(outer);   // "D" is the only linked note

        // The linked note sits beyond the ring, so it is further from the hub than any ring note
        Assert.True(Distance(outer[0], hub) > ring.Max(n => Distance(n, hub)));
    }

    [Fact]
    public void ApplyMoodView_ZeroSize_DoesNothingAndDoesNotCrash()
    {
        var data = HappyView();
        var before = data.Nodes.Select(n => n.X).ToList();   // positions before: untouched nodes

        // A page that has not been measured yet reports 0. If this throws, the test fails by itself.
        GraphLayout.ApplyMoodView(data, 0f, H);
        GraphLayout.ApplyMoodView(data, W, 0f);

        var after = data.Nodes.Select(n => n.X).ToList();
        Assert.Equal(before, after);   // nothing was moved
    }
}