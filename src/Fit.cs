using Godot;
namespace SlayTheNoob;

// Local head coordinates calibrated from the rig measurements in Dynamic Santa Hat 0.4.1.
// Cap width includes the alpha margins of our paper sprite. Never mirror the lettering.
internal readonly record struct Fit(float X, float Y, float Angle, float Width)
{
    internal static Fit? For(string? model) => model?.ToLowerInvariant() switch
    {
        "ironclad" => new Fit(73,25,100,177),
        "silent" => new Fit(105,12,96,201),
        "regent" => new Fit(135,-36,24,248),
        "necrobinder" => new Fit(53,-5,85,149),
        "defect" => new Fit(262,11,90,611),
        "fool" => new Fit(109,-21,100,267),
        "architect" => new Fit(109,3,95,122),
        _ => null
    };

    internal (Vector2 center, float tilt, float side)? Resolve(Transform2D bone, Rect2 box)
    {
        var center = bone * new Vector2(X, Y);
        var axis = bone.BasisXform(Vector2.FromAngle(Mathf.DegToRad(Angle)));
        float length = axis.Length() * Width;
        if (!center.IsFinite() || !axis.IsFinite() || length < 1 ||
            !box.Grow(box.Size.Y * .5f).HasPoint(center)) return null;
        if (axis.X < 0) axis = -axis;
        return (center, Mathf.Clamp(axis.Angle(), -.6f, .6f),
            Mathf.Clamp(length * 1.18f, box.Size.Y * .26f, box.Size.Y * .68f));
    }
}
