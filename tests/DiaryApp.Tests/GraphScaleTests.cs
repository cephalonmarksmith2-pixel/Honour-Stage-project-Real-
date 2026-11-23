using DiaryApp.Models;
using Xunit;

// Tests for the bubble-size setting: the nodeScale parameter of ApplyOverview and ApplyMoodView.
public class GraphScaleTests
{
    // ---------- Helpers: build the data the layout works on ----------

    // Each call builds a NEW GraphData, because the layout changes the nodes it is given
    private static GraphData Overview(float scale)
    {
        var notes = new List<Note>
        {
            new Note { Title = "A", Mood = Mood.Happy },
            new Note { Title = "B", Mood = Mood.Happy },
            new Note { Title = "C", Mood = Mood.Sad },
        };
        var data = GraphBuilder.BuildOverview(notes);
        GraphLayout.ApplyOverview(data, 1080f, 800f, scale);   // a wide screen, so the slot limit doesn't hide the effect
        return data;
    }

    // The Happy hub with three ring notes and one linked outer note ("A" links to the Sad note "D"),
    // laid out on a phone-shaped 400 x 800 screen at the given scale
    private static GraphData MoodView(float scale)
    {
        var notes = new List<Note>
        {
            new Note { Title = "A", Mood = Mood.Happy, NoteText = "see [[D]]" },
            new Note { Title = "B", Mood = Mood.Happy },
            new Note { Title = "C", Mood = Mood.Happy },
            new Note { Title = "D", Mood = Mood.Sad },
        };
        var data = GraphBuilder.BuildMoodView(notes, Mood.Happy);
        GraphLayout.ApplyMoodView(data, 400f, 800f, scale);
        return data;
    }

    // ---------- Overview ----------

    [Fact]
    public void ApplyOverview_BiggerScale_GivesBiggerBusiestCircle()
    {
        float normal = Overview(1f).Nodes.Max(n => n.Radius);
        float bigger = Overview(1.5f).Nodes.Max(n => n.Radius);

        Assert.True(bigger > normal);
    }

    [Fact]
    public void ApplyOverview_AbsurdScale_IsClampedToTheMaximum()
    {
        float absurd = Overview(5f).Nodes.Max(n => n.Radius);
        float largestAllowed = Overview(1.6f).Nodes.Max(n => n.Radius);   // 1.6 is the top of the allowed range

        // Assert.Equal, not "=": a single = would ASSIGN, and the 2 means "equal to 2 decimal places"
        Assert.Equal(largestAllowed, absurd, 2);
    }

    [Fact]
    public void ApplyOverview_TinyScale_IsClampedToTheMinimum()
    {
        float tiny = Overview(0.1f).Nodes.Max(n => n.Radius);
        float smallestAllowed = Overview(0.5f).Nodes.Max(n => n.Radius);   // 0.5 is the bottom of the allowed range

        Assert.Equal(smallestAllowed, tiny, 2);
        Assert.True(tiny > 0f);   // a setting of nearly zero must never make the circles vanish
    }

    // ---------- Mood view ----------

    [Fact]
    public void ApplyMoodView_BiggerScale_GivesBiggerHub()
    {
        var normal = MoodView(1f).Nodes.First(n => n.Kind == GraphNodeKind.Mood);
        var bigger = MoodView(1.6f).Nodes.First(n => n.Kind == GraphNodeKind.Mood);

        Assert.True(bigger.Radius > normal.Radius);
    }

    [Fact]
    public void ApplyMoodView_BiggestScale_NodesStillStayOnScreen()
    {
        var data = MoodView(1.6f);   // the largest setting is the one most likely to push something off screen

        foreach (var node in data.Nodes)
        {
            // The whole circle must fit, not just its centre. A tiny tolerance absorbs float rounding.
            Assert.True(node.X - node.Radius >= -0.01f, $"{node.Id} leaves the left edge");
            Assert.True(node.X + node.Radius <= 400f + 0.01f, $"{node.Id} leaves the right edge");
            Assert.True(node.Y - node.Radius >= -0.01f, $"{node.Id} leaves the top edge");
            Assert.True(node.Y + node.Radius <= 800f + 0.01f, $"{node.Id} leaves the bottom edge");
        }
    }
}