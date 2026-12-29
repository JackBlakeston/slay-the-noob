using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace SlayTheNoob;

// Draw in a 200 x 300 frame. Two canvas layers keep the actor inside the bars.
// Node2D has no input hitbox, so the room's controls keep receiving clicks.
internal sealed class Cage
{
    private static readonly int[] FrontBars = [0, 37, 66, 114, 143, 180];
    private static readonly int[] RearBars = [30, 60, 90, 120, 150];
    private float _depth;
    private Node2D? _shadow;
    private Node2D? _back;
    private Node2D? _front;
    private ulong _start;
    private bool _landed;
    private static AudioStreamWav? _clang;

    public void Place(Node parent, Rect2 box, ulong now)
    {
        if (!GodotObject.IsInstanceValid(_shadow) || !GodotObject.IsInstanceValid(_front) || !GodotObject.IsInstanceValid(_back))
        {
            Clear();
            var shadow = new Node2D { Name = "CageShadow", ShowBehindParent = true };
            shadow.Draw += () => DrawShadow(shadow);
            parent.AddChild(shadow);
            _shadow = shadow;
            _back = Layer(parent, true);
            _front = Layer(parent, false);
            _start = now;
            _landed = false;
        }
        float height = box.Size.Y * 1.36f + Mathf.Clamp(box.Size.Y * .44f, 50, 136);
        float width = Mathf.Max(box.Size.X * 1.10f, box.Size.Y * .82f);
        // Keep the apparent camera angle stable across narrow and wide hitboxes.
        float depth = Mathf.Min(34, 94 * .39f * (width / 200) / (height / 300));
        if (!Mathf.IsEqualApprox(depth, _depth))
        {
            _depth = depth;
            _shadow!.QueueRedraw();
            _front!.QueueRedraw();
            _back!.QueueRedraw();
        }
        float elapsed = (now - _start) / 1000f;
        const float impact = .42f;
        float offset = 0;
        if (elapsed < impact)
        {
            float t = elapsed / impact;
            offset = (1 - t * t) * (box.End.Y + height);
        }
        else
        {
            if (!_landed)
            {
                _landed = true;
                PlayClang(_front!);
            }
            float bounce = Mathf.Min((elapsed - impact) / .16f, 1);
            offset = height * .16f * bounce * (1 - bounce);
        }
        var topLeft = new Vector2(box.GetCenter().X - width / 2, box.End.Y - (260 + depth * .45f) * height / 300);
        var pose = new Transform2D(new(width / 200, 0), new(0, height / 300), topLeft);
        _shadow!.GlobalTransform = pose;
        pose.Origin -= Vector2.Down * offset;
        _front!.GlobalTransform = pose;
        _back!.GlobalTransform = pose;
    }

    private Node2D Layer(Node parent, bool behind)
    {
        var node = new Node2D
        {
            Name = behind ? "CageBack" : "CageFront",
            ShowBehindParent = behind
        };
        node.Draw += () => DrawLayer(node, behind);
        parent.AddChild(node);
        return node;
    }

    // The footprint stays on the floor while both halves fall past the hat.
    private void DrawShadow(Node2D node)
    {
        for (int i = 0; i < 5; i++)
        {
            node.DrawSetTransform(new Vector2(100, 260), 0, new Vector2(1, _depth / 94));
            node.DrawCircle(Vector2.Zero, 106 - i * 5, new Color(0, 0, 0, .13f));
        }
    }

    private void DrawLayer(Node2D node, bool behind)
    {
        var edge = new Color("171721");
        var metal = new Color(behind ? "363441" : "535060");
        var light = new Color(behind ? "635962" : "b99568");
        void Beam(Vector2 a, Vector2 b, float thickness)
        {
            node.DrawLine(a, b, edge, thickness + 3, true);
            node.DrawLine(a, b, metal, thickness, true);
            var rim = (b - a).Normalized().Orthogonal() * (thickness * .32f);
            node.DrawLine(a + rim, b + rim, light, 1.4f, true);
        }
        // Each hoop is split at the two tangents. The far arcs are occluded by
        // the seated player, while the near arcs pass in front of their feet.
        Vector2 Point(float angle, float y) =>
            new(100 + 94 * Mathf.Cos(angle), y + (behind ? -1 : 1) * _depth * Mathf.Sin(angle));
        void Hoop(float y)
        {
            var path = new Vector2[33];
            for (int i = 0; i < path.Length; i++) path[i] = Point(i * Mathf.Pi / 32, y);
            node.DrawPolyline(path, edge, 12, true);
            node.DrawPolyline(path, metal, 8, true);
            for (int i = 0; i < path.Length; i++) path[i].Y -= 3;
            node.DrawPolyline(path, light, 1.6f, true);
        }
        foreach (int degrees in behind ? RearBars : FrontBars)
        {
            float angle = Mathf.DegToRad(degrees);
            Beam(Point(angle, 38), Point(angle, 260), degrees is 0 or 180 ? 7 : 4);
        }
        Hoop(260);
        Hoop(38);
        foreach (int degrees in behind ? RearBars : FrontBars)
        {
            foreach (float y in new[] { 38f, 260f })
            {
                var stud = Point(Mathf.DegToRad(degrees), y);
                node.DrawCircle(stud, 3.6f, edge);
                node.DrawCircle(stud - Vector2.One * .7f, 2.2f, light);
            }
        }
        if (behind) return;
        // The lock bridges the two central uprights, below the character's hands.
        float latch = 195 + _depth * Mathf.Sin(Mathf.DegToRad(66));
        Beam(new(61, latch), new(139, latch), 8);
        var pivot = new Vector2(100, latch + 3);
        node.DrawArc(pivot, 10, Mathf.Pi, Mathf.Tau, 16, edge, 9, true);
        node.DrawArc(pivot, 10, Mathf.Pi, Mathf.Tau, 16, light, 4, true);
        node.DrawRect(new Rect2(82, latch + 2, 36, 31), edge);
        node.DrawRect(new Rect2(85, latch + 5, 30, 25), new Color("cf8737"));
        node.DrawRect(new Rect2(85, latch + 5, 30, 5), new Color("ffd783"));
        node.DrawCircle(new(100, latch + 15), 4, edge);
        node.DrawLine(new(100, latch + 16), new(100, latch + 24), edge, 4);
    }

    private static void PlayClang(Node parent)
    {
        var settings = SaveManager.Instance?.SettingsSave;
        if (settings is null) return;
        float gain = Mathf.Clamp(settings.VolumeMaster * settings.VolumeSfx, 0, 1);
        if (gain <= 0) return;
        var sound = new AudioStreamPlayer
        {
            Name = "CageClang",
            Stream = _clang ??= MakeClang(),
            VolumeDb = Mathf.LinearToDb(gain * .38f)
        };
        parent.AddChild(sound);
        sound.Finished += sound.QueueFree;
        sound.Play();
    }

    // Short, inharmonic metallic strike with a lower, delayed rattle.
    private static AudioStreamWav MakeClang()
    {
        const int rate = 22050;
        var samples = new byte[rate];
        for (int i = 0; i < samples.Length / 2; i++)
        {
            double t = (double)i / rate;
            double ring = .36 * Math.Sin(Math.Tau * 492 * t) * Math.Exp(-11 * t)
                        + .29 * Math.Sin(Math.Tau * 1311 * t) * Math.Exp(-16 * t)
                        + .22 * Math.Sin(Math.Tau * 3059 * t) * Math.Exp(-33 * t);
            if (t > .055)
                ring += .12 * Math.Sin(Math.Tau * 327 * (t - .055)) * Math.Exp(-32 * (t - .055));
            short sample = (short)(ring * short.MaxValue);
            samples[i * 2] = (byte)sample;
            samples[i * 2 + 1] = (byte)(sample >> 8);
        }
        return new AudioStreamWav { MixRate = rate, Format = AudioStreamWav.FormatEnum.Format16Bits, Data = samples };
    }

    public void Clear()
    {
        foreach (var layer in new[] { _front, _back, _shadow })
        {
            if (!GodotObject.IsInstanceValid(layer)) continue;
            layer!.Hide();
            layer.QueueFree();
        }
        _shadow = null;
        _front = null;
        _back = null;
    }
}
