namespace DiaryApp.Models;

// Decides WHERE each node goes and how big it is. The builder decides WHAT exists.
// Plain C# with no MAUI types, so it can be unit tested on the laptop.
public static class GraphLayout
{
    // ---------- Constants ----------

    // Overview circles: smallest and largest radius, in screen units. The final radius is also
    // capped so the circle always fits inside its slot, whatever the screen size.
    private const float MinRadius = 25f;
    private const float MaxRadius = 80f;
    private const float Margin = 8f;        // breathing room between a circle and its slot edge

    // The user's bubble-size setting is kept inside this range, so nothing can leave the screen.
    // 1 means "as designed"; 1.5 means 50% bigger.
    private const float MinScale = 0.5f;
    private const float MaxScale = 1.6f;

    // Mood view: sizes and distances are fractions of "half" (half the shorter screen side),
    // so the whole picture always fits, on any screen. The second number is a floor for tiny screens.
    private const float HubFraction = 0.18f;     private const float HubFloor = 20f;
    private const float RingFraction = 0.09f;    private const float RingFloor = 14f;
    private const float OuterFraction = 0.07f;   private const float OuterFloor = 10f;
    private const float RingDistance = 0.5f;     // how far out the ring notes sit
    private const float OuterDistance = 0.85f;   // how far out the linked notes sit

    // ---------- Overview: one circle per mood, side by side ----------

    // nodeScale has a default, so existing callers and tests that pass three arguments still work.
    public static void ApplyOverview(GraphData data, float width, float height, float nodeScale = 1f)
    {
        // Before the page has a size, or with no nodes, there is nothing sensible to do.
        // This also avoids dividing by zero below.
        if (width <= 0 || height <= 0 || data.Nodes.Count == 0) return;

        nodeScale = Math.Clamp(nodeScale, MinScale, MaxScale);   // MinScale <= MaxScale, so Clamp is safe

        // The screen is split into equal slots, one per node (the builder gives them in screen order)
        float slotWidth = width / data.Nodes.Count;

        // Biggest circle that fits: half a slot or half the height, whichever is smaller
        float limit = MathF.Min(slotWidth, height) / 2f - Margin;
        limit = MathF.Max(limit, 1f);                       // on a tiny screen, never zero or negative

        // Both ends of the size range are scaled together and capped by the limit,
        // so smallest is never above largest
        float smallest = MathF.Min(MinRadius * nodeScale, limit);
        float largest = MathF.Min(MaxRadius * nodeScale, limit);

        int biggestCount = data.Nodes.Max(n => n.Count);    // the busiest mood sets the top of the scale

        for (int i = 0; i < data.Nodes.Count; i++)
        {
            var node = data.Nodes[i];

            node.X = slotWidth * (i + 0.5f);                // the middle of slot i
            node.Y = height / 2f;                           // vertically centred

            // 0 for an empty mood, 1 for the busiest. (float) avoids whole-number division giving 0.
            float share = biggestCount == 0 ? 0f : (float)node.Count / biggestCount;

            node.Radius = smallest + (largest - smallest) * share;
        }
    }

    // ---------- Mood view: hub in the centre, its notes on a ring, linked notes further out ----------

    public static void ApplyMoodView(GraphData data, float width, float height, float nodeScale = 1f)
    {
        if (width <= 0 || height <= 0 || data.Nodes.Count == 0) return;

        nodeScale = Math.Clamp(nodeScale, MinScale, MaxScale);

        var hub = data.Nodes.FirstOrDefault(n => n.Kind == GraphNodeKind.Mood);
        if (hub is null) return;

        float centreX = width / 2f;
        float centreY = height / 2f;
        float half = MathF.Min(width, height) / 2f;          // distances are fractions of this, so it always fits

        // Ring notes hang off the hub; everything else is an outer note hanging off a ring note
        var ring = data.Nodes.Where(n => n.ParentId == hub.Id).ToList();
        var outer = data.Nodes.Where(n => n != hub && n.ParentId != hub.Id).ToList();

        // The hub, in the centre
        hub.X = centreX;
        hub.Y = centreY;
        hub.Radius = MathF.Max(half * HubFraction, HubFloor) * nodeScale;

        // Ring notes, evenly spaced. Remember each one's angle so its linked notes can use it.
        var angleOf = new Dictionary<string, float>();
        float step = ring.Count > 0 ? 2f * MathF.PI / ring.Count : 2f * MathF.PI;   // the angle between neighbours

        for (int i = 0; i < ring.Count; i++)
        {
            float angle = step * i - MathF.PI / 2f;          // start at the top, then go round like a clock
            ring[i].X = centreX + half * RingDistance * MathF.Cos(angle);
            ring[i].Y = centreY + half * RingDistance * MathF.Sin(angle);
            ring[i].Radius = MathF.Max(half * RingFraction, RingFloor) * nodeScale;
            angleOf[ring[i].Id] = angle;
        }

        // Outer notes: the same direction as their parent, further out, fanned out if there are several
        foreach (var group in outer.GroupBy(n => n.ParentId))
        {
            var children = group.ToList();
            float parentAngle = angleOf.TryGetValue(group.Key ?? "", out var a) ? a : 0f;
            float gap = step / (children.Count + 1);         // keeps the fan inside the parent's slice

            for (int k = 0; k < children.Count; k++)
            {
                float angle = parentAngle + (k - (children.Count - 1) / 2f) * gap;
                children[k].X = centreX + half * OuterDistance * MathF.Cos(angle);
                children[k].Y = centreY + half * OuterDistance * MathF.Sin(angle);
                children[k].Radius = MathF.Max(half * OuterFraction, OuterFloor) * nodeScale;
            }
        }
    }

    // ---------- Tapping ----------

    // Returns the node under a tap, or null if the tap hit empty space.
    // If circles overlap, the node whose centre is nearest the tap wins.
    public static GraphNode? FindNodeAt(GraphData data, float x, float y)
    {
        GraphNode? best = null;
        float bestDistance = float.MaxValue;

        foreach (var node in data.Nodes)
        {
            float dx = x - node.X;
            float dy = y - node.Y;
            float distanceSquared = dx * dx + dy * dy;      // comparing squares avoids a square root

            if (distanceSquared <= node.Radius * node.Radius && distanceSquared < bestDistance)
            {
                best = node;
                bestDistance = distanceSquared;
            }
        }

        return best;
    }
}