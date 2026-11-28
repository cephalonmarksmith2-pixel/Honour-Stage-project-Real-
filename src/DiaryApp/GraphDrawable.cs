using DiaryApp.Models;
using Microsoft.Maui.Graphics;

namespace DiaryApp;

// Draws the graph. The Graph page owns one of these and gives it fresh data whenever the graph changes.
public class GraphDrawable : IDrawable
{
    public GraphData? Data { get; set; }      // null until the page has something to show

    // The text-size setting: 1 means as designed, 1.5 means 50% bigger. The Graph page sets it from Settings.
    public float TextScale { get; set; } = 1f;

    // The GraphicsView calls this every time it needs to repaint
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        // Nothing to draw: say so, instead of leaving a blank screen
        if (Data is null || Data.Nodes.Count == 0)
        {
            canvas.FontColor = Colors.Gray;
            canvas.FontSize = 18;
            canvas.DrawString("No notes yet",
                dirtyRect.X, dirtyRect.Y, dirtyRect.Width, dirtyRect.Height,
                HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        // Edges FIRST, so the circles sit on top of the lines
        var byId = Data.Nodes.ToDictionary(n => n.Id);     // find a node from its id
        canvas.StrokeColor = Colors.Gray;

        foreach (var edge in Data.Edges)
        {
            // Skip a line if either end is missing, instead of crashing
            if (!byId.TryGetValue(edge.FromId, out var from)) continue;
            if (!byId.TryGetValue(edge.ToId, out var to)) continue;

            canvas.StrokeSize = 2 + edge.Weight;           // a heavier connection is a thicker line
            canvas.DrawLine(from.X, from.Y, to.X, to.Y);
        }

        // Then each node: a filled circle with its label
        foreach (var node in Data.Nodes)
        {
            // Mood nodes also show how many notes they hold
            string text = node.Kind == GraphNodeKind.Mood
                ? $"{node.Label} ({node.Count})"
                : node.Label;

            DrawBubble(canvas, node.X, node.Y, node.Radius, MoodColour(node.Mood), text, TextScale);
        }
    }

    // Draws ONE circle with its label. Public and static so the Settings preview can use the very same
    // code: what you see in Settings is then exactly what the graph draws.
    public static void DrawBubble(ICanvas canvas, float x, float y, float radius, Color colour, string text, float textScale)
    {
        canvas.FillColor = colour;
        canvas.FillCircle(x, y, radius);

        canvas.FontColor = Colors.White;
        // The text scales with the circle (kept between 9 and 18), then the user's text setting is applied on top
        canvas.FontSize = Math.Clamp(radius * 0.35f, 9f, 18f) * textScale;
        canvas.DrawString(text,
            x - radius, y - radius,                       // a box exactly covering the circle
            radius * 2, radius * 2,
            HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    // One colour per mood. A mood added to the enum later falls into the default until it is given its own.
    // Public so the Settings preview can use the same colours.
    public static Color MoodColour(Mood? mood) => mood switch
    {
        Mood.Happy   => Colors.DarkOrange,
        Mood.Neutral => Colors.SlateGray,
        Mood.Sad     => Colors.SteelBlue,
        _            => Colors.MediumPurple
    };
}