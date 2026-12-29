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
        var steel = new Color(behind ? "353443" : "545263");
        var rim = new Color(behind ? "69575a" : "c4a06a");
        void Beam(Vector2 a, Vector2 b, float width)
        {
            node.DrawLine(a, b, edge, width + 3, true);
            node.DrawLine(a, b, steel, width, true);
            var n = (b - a).Normalized().Orthogonal();
            if (n.Y > 0) n = -n;
            node.DrawLine(a + n * width * .32f, b + n * width * .32f, rim, 1.5f, true);
        }
        void Rivet(Vector2 p)
        {
            node.DrawCircle(p, 3.4f, edge);
            node.DrawCircle(p - Vector2.One * .7f, 2.1f, rim);
        }
        // The near wall changes sides across the fire. Split both the rails
        // and uprights by visibility so the seated sprite hides the far wall.
        float z = behind ? -1 : 1;
        float side = _view.Turn > 0 ? -z : z;
        Vector2 P(float x, float d, float y) => _view.Point(x, d, y);
        void Post(float x, float d, float w) => Beam(P(x,d,38), P(x,d,260), w);
        if (behind)
        {
            foreach (float x in new[] { -.66f, -.33f, 0, .33f, .66f }) Post(x, z, 3);
            Post(side, z, 7);
        }
        else
        {
            Post(-1, z, 7);
            Post(1, z, 7);
            Post(-.72f, z, 4);
            Post(.72f, z, 4);
        }
        if (Mathf.Abs(_view.Forward.X) > 5)
        {
            Post(side, -.33f, 3);
            Post(side, .33f, 3);
        }
        if (!behind && Mathf.Abs(_view.Forward.X) > .5f) Post(side, -1, 7);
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
        Beam(P(-.72f,1,197), P(.72f,1,197), 7);
        var pivot = P(0,1,197);
        var axis = _view.Across / 78;
        node.DrawSetTransformMatrix(new Transform2D(axis, Vector2.Down, pivot));
        node.DrawArc(new(0,3), 10, Mathf.Pi, Mathf.Tau, 16, edge, 9, true);
        node.DrawArc(new(0,3), 10, Mathf.Pi, Mathf.Tau, 16, rim, 4, true);
        node.DrawRect(new Rect2(-18,2,36,31), edge);
        node.DrawRect(new Rect2(-15,5,30,25), new Color("cf8737"));
        node.DrawRect(new Rect2(-15,5,30,5), new Color("ffd783"));
        node.DrawCircle(new(0,15), 4, edge);
        node.DrawLine(new(0,16), new(0,24), edge, 4);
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
