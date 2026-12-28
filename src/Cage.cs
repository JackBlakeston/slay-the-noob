using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace SlayTheNoob;

// Draw in a 200 x 300 frame. Two canvas layers keep the actor inside the bars.
// Node2D has no input hitbox, so the room's controls keep receiving clicks.
internal sealed class Cage
{
    private Node2D? _back;
    private Node2D? _front;
    private ulong _start;
    private bool _landed;
    private static AudioStreamWav? _clang;

    public void Place(Node parent, Rect2 box, ulong now)
    {
        if (!GodotObject.IsInstanceValid(_front) || !GodotObject.IsInstanceValid(_back))
        {
            Clear();
            _back = Layer(parent, true);
            _front = Layer(parent, false);
            _start = now;
            _landed = false;
        }
        float height = box.Size.Y * 1.12f + Mathf.Clamp(box.Size.Y * .44f, 50, 136);
        float width = Mathf.Max(box.Size.X * 1.12f, box.Size.Y * .88f);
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
        var topLeft = new Vector2(box.GetCenter().X - width / 2, box.End.Y + 12 - height - offset);
        var pose = new Transform2D(new(width / 200, 0), new(0, height / 300), topLeft);
        _front!.GlobalTransform = pose;
        _back!.GlobalTransform = pose;
    }

    private static Node2D Layer(Node parent, bool behind)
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

    private static void DrawLayer(Node2D node, bool behind)
    {
        var edge = new Color("201b26");
        var metal = new Color(behind ? "433744" : "67505a");
        var light = new Color(behind ? "69515a" : "be8052");
        void Beam(Vector2 a, Vector2 b, float thickness)
        {
            node.DrawLine(a, b, edge, thickness + 3, true);
            node.DrawLine(a, b, metal, thickness, true);
            var rim = (b - a).Normalized().Orthogonal() * (thickness * .32f);
            node.DrawLine(a + rim, b + rim, light, 1.6f, true);
        }
        if (behind)
        {
            for (int x = 20; x < 200; x += 40)
                Beam(new(x, 19), new(x, 276), 5);
            Beam(new(5, 277), new(195, 277), 10);
            return;
        }
        // Open center keeps the lettering and character's face readable.
        foreach (int x in new[] { 5, 39, 68, 132, 161, 195 })
        {
            Beam(new(x, 20), new(x, 292), x is 5 or 195 ? 10 : 4);
            Beam(new(x, 20), new(100, 2), 5);
        }
        foreach (int y in new[] { 21, 291 })
        {
            Beam(new(-3, y), new(203, y), 14);
            foreach (int x in new[] { 6, 40, 100, 160, 194 })
            {
                node.DrawCircle(new(x, y), 4, edge);
                node.DrawCircle(new(x - 1, y - 1), 2.5f, light);
            }
        }
        Beam(new(66, 227), new(134, 227), 8);
        node.DrawArc(new(100, 230), 10, Mathf.Pi, Mathf.Tau, 16, edge, 9, true);
        node.DrawArc(new(100, 230), 10, Mathf.Pi, Mathf.Tau, 16, light, 4, true);
        node.DrawRect(new Rect2(82, 229, 36, 31), edge);
        node.DrawRect(new Rect2(85, 232, 30, 25), new Color("e4a449"));
        node.DrawCircle(new(100, 242), 4, edge);
        node.DrawLine(new(100, 243), new(100, 251), edge, 4);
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
        foreach (var layer in new[] { _front, _back })
        {
            if (!GodotObject.IsInstanceValid(layer)) continue;
            layer!.Hide();
            layer.QueueFree();
        }
        _front = null;
        _back = null;
    }
}
