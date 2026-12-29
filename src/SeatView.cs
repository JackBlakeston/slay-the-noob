using Godot;

namespace SlayTheNoob;

// Project horizontal floor axes into the rest site's elevated camera. Screen Y
// grows toward the viewer. Keep verticals upright, even on mirrored parents.
internal readonly struct SeatView
{
    internal readonly Vector2 Across;
    internal readonly Vector2 Forward;
    internal readonly float Depth;
    internal readonly float Turn;

    internal static float Facing(float x, float center, float span) =>
        Mathf.Clamp((center - x) / Mathf.Max(span, 1), -1, 1);

    internal SeatView(float facing, float width, float height)
    {
        Turn = facing;
        float yaw = Mathf.DegToRad(32 * facing);
        float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
        const float side = .78f;
        float radius = 94 / (c + side * Mathf.Abs(s));
        float drop = Mathf.Min(radius * .39f * (width / 200) / (height / 300),
            34 / (Mathf.Abs(s) + side * c));
        Across = new Vector2(radius * c, -drop * s);
        Forward = new Vector2(radius * side * s, drop * side * c);
        Depth = Mathf.Abs(Across.Y) + Forward.Y;
    }

    internal Vector2 Point(float x, float z, float y) =>
        new Vector2(100, y) + Across * x + Forward * z;
}
