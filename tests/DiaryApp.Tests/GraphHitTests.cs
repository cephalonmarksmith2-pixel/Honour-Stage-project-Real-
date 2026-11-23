using DiaryApp.Models;
using Xunit;

// Tests for GraphLayout.FindNodeAt: which circle (if any) is under a tap.
public class GraphHitTests
{
    // Builds and lays out an overview, so the nodes have real positions to tap.
    // The overview has one node per mood, in screen order: Happy, Neutral, Sad.
    private static GraphData Overview()
    {
        var notes = new List<Note>
        {
            new Note { Title = "A", Mood = Mood.Happy },
            new Note { Title = "B", Mood = Mood.Sad },
        };
        var data = GraphBuilder.BuildOverview(notes);
        GraphLayout.ApplyOverview(data, 400f, 800f);
        return data;
    }

    [Fact]
    public void FindNodeAt_TapOnTheCentreOfANode_ReturnsThatNode()
    {
        var data = Overview();
        var target = data.Nodes[0];

        var found = GraphLayout.FindNodeAt(data, target.X, target.Y);

        Assert.Same(target, found);   // Same: the very same object, not just an equal one
    }

    [Fact]
    public void FindNodeAt_TapOnEmptySpace_ReturnsNull()
    {
        var data = Overview();

        // (0, 0) is the top left corner of the screen. The nodes sit in a row across the middle,
        // so nothing is anywhere near it.
        var found = GraphLayout.FindNodeAt(data, 0f, 0f);

        Assert.Null(found);
    }

    [Fact]
    public void FindNodeAt_TapJustInsideTheEdge_Hits_JustOutside_Misses()
    {
        var data = Overview();
        var target = data.Nodes[0];

        // Tapping level with the centre, one unit either side of the circle's right edge.
        // This is the "off by one" boundary where a < that should have been <= would show up.
        var inside = GraphLayout.FindNodeAt(data, target.X + target.Radius - 1f, target.Y);
        var outside = GraphLayout.FindNodeAt(data, target.X + target.Radius + 1f, target.Y);

        Assert.Same(target, inside);   // just inside the edge: a hit
        Assert.Null(outside);          // just outside: nothing is there (the next circle is further away)
    }

    [Fact]
    public void FindNodeAt_OverlappingNodes_NearestCentreWins()
    {
        var data = Overview();
        var first = data.Nodes[0];     // Happy: the big circle
        var second = data.Nodes[1];    // Neutral: a smaller one

        // Put the smaller circle 10 units to the right of the big one's centre, so they overlap heavily
        second.X = first.X + 10f;
        second.Y = first.Y;

        // This tap is inside BOTH circles, but exactly on the second one's centre
        var onSecond = GraphLayout.FindNodeAt(data, second.X, second.Y);
        Assert.Same(second, onSecond);

        // This tap is also inside both circles, but 5 units from the first's centre and 15 from the second's
        var nearFirst = GraphLayout.FindNodeAt(data, first.X - 5f, first.Y);
        Assert.Same(first, nearFirst);
    }
}