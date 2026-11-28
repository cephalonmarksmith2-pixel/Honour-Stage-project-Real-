using DiaryApp.Models;
using Microsoft.Maui.Graphics;

namespace DiaryApp;

// The example on the Settings page: a big "mood" bubble and a smaller "note" bubble joined by a line,
// drawn with the same code as the real graph. It is a guide: the real sizes also depend on the
// screen and on how many notes there are.
public class BubblePreviewDrawable : IDrawable
{
    public float Scale { get; set; } = 1f;       // the bubble-size setting
    public float TextScale { get; set; } = 1f;   // the text-size setting

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float centreY = dirtyRect.Height / 2f;
        float bigX = dirtyRect.Width * 0.3f;      // the mood bubble sits on the left...
        float smallX = dirtyRect.Width * 0.7f;    // ...and the note bubble on the right

        // Base sizes: at the largest setting (1.6) the big one is 64 across half, which fits a 150 high preview
        float bigRadius = 40f * Scale;
        float smallRadius = 22f * Scale;

        // The line first, so the bubbles sit on top of it (the same order as the real graph)
        canvas.StrokeColor = Colors.Gray;
        canvas.StrokeSize = 3;
        canvas.DrawLine(bigX, centreY, smallX, centreY);

        GraphDrawable.DrawBubble(canvas, bigX, centreY, bigRadius,
            GraphDrawable.MoodColour(Mood.Happy), "Happy (4)", TextScale);
        GraphDrawable.DrawBubble(canvas, smallX, centreY, smallRadius,
            GraphDrawable.MoodColour(Mood.Neutral), "Run 5", TextScale);
    }
}