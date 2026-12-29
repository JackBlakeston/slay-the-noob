using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace SlayTheNoob;

// Draw in a 200 x 300 frame. Two canvas layers keep the actor inside the bars.
// Node2D has no input hitbox, so the room's controls keep receiving clicks.
internal sealed class Cage
{
    private SeatView _view;
    private Node2D? _shadow;
    private Node2D? _back;
    private Node2D? _front;
    private ulong _start;
    private bool _landed;
    private static AudioStreamWav? _clang;

    public void Place(Node parent, Rect2 box, ulong now, float facing)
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
        var view = new SeatView(facing, width, height);
        if (!view.Across.IsEqualApprox(_view.Across) || !view.Forward.IsEqualApprox(_view.Forward))
        {
            _view = view;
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
        var topLeft = new Vector2(box.GetCenter().X - width / 2, box.End.Y - (260 + _view.Depth * .45f) * height / 300);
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
            float r = 1.10f - i * .06f;
            node.DrawColoredPolygon(new[] {
                _view.Point(-r, -r, 260), _view.Point(r, -r, 260),
                _view.Point(r, r, 260), _view.Point(-r, r, 260)
            }, new Color(0, 0, 0, .12f));
        }
    }

    private void DrawLayer(Node2D node, bool behind)
    {
        var edge = new Color("16151e");
        var steel = new Color(behind ? "302f39" : "504c56");
        var rim = new Color(behind ? "60545a" : "dfad69");
        var bronze = new Color(behind ? "493940" : "96613e");
        var gleam = new Color("ffe09c");
        void Beam(Vector2 a, Vector2 b, float width)
        {
            node.DrawLine(a, b, edge, width + 3, true);
            node.DrawLine(a, b, steel, width, true);
            var n = (b - a).Normalized().Orthogonal();
            if (n.Y > 0 || (n.Y == 0 && n.X * _view.Turn < 0)) n = -n;
            if (!behind && width >= 7)
                node.DrawLine(a - n * width * .31f, b - n * width * .31f, new Color("34303a"), width * .28f, true);
            node.DrawLine(a + n * width * .32f, b + n * width * .32f, rim, 1.5f, true);
        }
        void Rivet(Vector2 p)
        {
            node.DrawCircle(p, 3.4f, edge);
            node.DrawCircle(p - Vector2.One * .7f, 2.1f, rim);
            if (!behind) node.DrawCircle(p - Vector2.One * 1.3f, .9f, gleam);
        }
        // The near wall changes sides across the fire. Split both the rails
        // and uprights by visibility so the seated sprite hides the far wall.
        float z = behind ? -1 : 1;
        float side = _view.Turn > 0 ? -z : z;
        Vector2 P(float x, float d, float y) => _view.Point(x, d, y);
        const float rail = 179;
        void Corner(float x, float d) => Beam(P(x, d, 38), P(x, d, 260), 7);
        if (behind) Corner(side, z);
        else
        {
            Corner(-1, z);
            Corner(1, z);
            if (Mathf.Abs(_view.Forward.X) > .5f) Corner(side, -1);
            foreach (float x in new[] { -1f, 1f })
                Beam(P(x, z, 66), P(x * .63f, z, 38), 5);
        }

        // Wrap the grille around all four walls below a single continuous rail.
        // Leave only the front window open above the rail.
        void Grille(Vector2 from, Vector2 to, int gaps, bool fullHeight)
        {
            for (int i = 1; i < gaps; i++)
            {
                var joint = from.Lerp(to, (float)i / gaps);
                var top = fullHeight ? joint - Vector2.Down * (rail - 38) : joint;
                Beam(top, joint + Vector2.Down * (260 - rail), 3);
            }
            Beam(from, to, 7);
        }
        float sideWidth = Mathf.Abs(_view.Forward.X) * 2;
        if (sideWidth > 1)
            Grille(P(side, -1, rail), P(side, 1, rail), Mathf.Clamp((int)(sideWidth / 12), 1, 4), fullHeight: true);
        Grille(P(-1, z, rail), P(1, z, rail), 6, fullHeight: behind);
        foreach (float y in new[] { 38f, 260f })
        {
            if (Mathf.Abs(_view.Forward.X) > .5f) Beam(P(side,-1,y), P(side,1,y), 9);
            Beam(P(-1,z,y), P(1,z,y), 10);
            foreach (float x in new[] { -.96f, -.44f, .44f, .96f }) Rivet(P(x,z,y));
            Rivet(P(side,0,y));
        }
        if (behind) return;
        // Project the whole door hardware onto the front face. Its horizontal
        // axis follows the rail, and the shackle still hangs vertically.
        void Collar(Vector2 p)
        {
            node.DrawRect(new Rect2(p.X - 6, p.Y - 4, 12, 8), edge);
            node.DrawRect(new Rect2(p.X - 5, p.Y - 3, 10, 6), bronze);
            node.DrawRect(new Rect2(p.X - 5, p.Y - 3, 10, 1.5f), rim);
        }
        foreach (float x in new[] { -1f, 1f })
        {
            Collar(P(x, 1, 49));
            Collar(P(x, 1, 249));
            Rivet(P(x, 1, rail));
        }
        if (Mathf.Abs(_view.Forward.X) > 5)
        {
            Collar(P(side, -1, 49));
            Collar(P(side, -1, 249));
        }
        var pivot = P(0, 1, rail);
        var axis = _view.Across / 78;
        node.DrawSetTransformMatrix(new Transform2D(axis, Vector2.Down, pivot));
        // Express the outward extrusion in the door's sheared coordinate system.
        // This keeps the top visible and swaps the shaded cheek across the fire.
        var outwards = _view.Forward * (18f / (78 * .78f));
        float dx = outwards.X / axis.X;
        var depth = new Vector2(dx, outwards.Y - dx * axis.Y);
        var arch = new Vector2(0, 5) + depth * .5f;
        node.DrawArc(arch, 11, Mathf.Pi, Mathf.Tau, 24, edge, 10, true);
        node.DrawArc(arch, 11, Mathf.Pi, Mathf.Tau, 24, bronze, 6, true);
        node.DrawArc(arch - Vector2.Down, 11, Mathf.Pi, Mathf.Tau, 24, rim, 3, true);
        node.DrawArc(arch - Vector2.Down, 12, 3.65f, 4.95f, 12, gleam, 1.6f, true);

        Vector2[] Outline(float w, float top, float bottom) =>
        [
            new(-w + 5, top), new(w - 5, top), new(w, top + 5), new(w, bottom - 5),
            new(w - 5, bottom), new(-w + 5, bottom), new(-w, bottom - 5), new(-w, top + 5)
        ];
        var body = Outline(20, 2, 36);
        node.DrawColoredPolygon(body, edge);
        for (int i = 0; i < body.Length; i++)
        {
            var a = body[i];
            var b = body[(i + 1) % body.Length];
            if ((b - a).Cross(depth) <= .01f) continue;
            var shade = i switch {
                0 => new Color("ffcd70"),
                1 or 7 => new Color("bb7436"),
                2 or 6 => new Color("824024"),
                _ => new Color("512830")
            };
            node.DrawColoredPolygon([a, b, b + depth, a + depth], shade);
            node.DrawLine(a, b, edge, 2, true);
            node.DrawLine(a, a + depth, edge, 1.5f, true);
            node.DrawLine(b, b + depth, edge, 1.5f, true);
        }
        node.DrawSetTransformMatrix(new Transform2D(axis, Vector2.Down, pivot + outwards));
        node.DrawColoredPolygon(body, edge);
        node.DrawColoredPolygon(Outline(17.5f, 4, 34), bronze);
        node.DrawColoredPolygon(Outline(17.5f, 4, 31), gleam);
        node.DrawColoredPolygon(Outline(15.5f, 7, 31), new Color("e49a3b"));
        void Keyhole(float y, Color color)
        {
            node.DrawCircle(new(0, y), 5, color);
            node.DrawColoredPolygon([new(-1.5f, y), new(1.5f, y), new(4, y + 11), new(-4, y + 11)], color);
        }
        Keyhole(17.5f, gleam);
        Keyhole(16, edge);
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
