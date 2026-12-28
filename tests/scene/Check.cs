using System.Reflection;
using CombatStats;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SlayTheNoob;

public partial class Check : Node
{
    private int _checks;
    private void Verify(bool ok, string detail)
    {
        if (!ok) throw new Exception("Failed: " + detail);
        _checks++;
    }
    private NCreature Spawn(ulong id, int x)
    {
        var node = new NCreature { Position = new Vector2(x,200), Size = new Vector2(120,200) };
        AddChild(node);
        NCombatRoom.Instance.Nodes[node.Entity] = node;
        CombatManager.Instance.State.Players.Add(new Player(id,node.Entity));
        return node;
    }
    private static Sprite2D? Hat(Node node) => node.GetNodeOrNull<Sprite2D>("SlayTheNoobHat");
    private async Task WaitPoll() => await ToSignal(GetTree().CreateTimer(0.18), SceneTreeTimer.SignalName.Timeout);
    private void Keys(bool down)
    {
        foreach (var key in new[]{ Key.Ctrl, Key.Shift, Key.H })
        {
            using var ev = new InputEventKey { Keycode = key, Pressed = down };
            Input.ParseInputEvent(ev);
        }
    }
    // Set up only in this isolated test scene. The shipping mod never writes to the meter.
    private static void Set(string name,object? value) =>
        typeof(Tracker).GetField(name, BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,value);
    private static void Changed() =>
        typeof(Tracker).GetMethod("Changed", BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,null);

    public override async void _Ready()
    {
        try
        {
            var a = Spawn(55, 190);
            var b = Spawn(66, 600);
            b.Visuals.SpineBody.Head = new Vector2(650,225);
            SlayTheNoob.ModEntry.Initialize();
            SlayTheNoob.ModEntry.Initialize();
            await WaitPoll();
            Verify(Hat(a) == null && Hat(b) == null, "unbound meter hidden");
            Keys(true);
            await WaitPoll();
            Verify(Hat(a) != null && Hat(b)==null, "shortcut pressed once while held");
            Keys(false);
            await WaitPoll();
            Keys(true);
            await WaitPoll();
            Verify(Hat(a) == null && Hat(b)!=null, "preview moves");
            Keys(false);
            await WaitPoll();
            Keys(true);
            await WaitPoll();
            Keys(false);
            Verify(Hat(a)==null && Hat(b)==null,"shortcut clears");
            var run = new RunLog();
            var first = new CombatLog { Result = "won" };
            first.For("55").DamageDealt = 15;
            first.For("66").DamageDealt = 3;
            var live = new CombatLog { Result = "in progress" };
            live.For("55").DamageDealt = 0;
            live.For("66").DamageDealt = 5;
            run.Combats.Add(first);
            run.Combats.Add(live);
            Set("_run",run);
            Set("_combat",live);
            Changed();
            Verify(Tracker.RunTotals()["66"].DamageDealt == 8,"meter includes live fight once");
            Verify(Meter.Read()![55] == 15 && Meter.Read()![66] == 8, "meter ID binding");
            await WaitPoll();
            var cap = Hat(b);
            Verify(cap != null && Hat(a)==null, "one hat on lower player");
            Verify(cap!.Texture.GetWidth() > 0 && cap.Texture.GetHeight() > 0, "texture decoded");
            Verify(!cap.TopLevel && cap.ZIndex == 0 && cap.ZAsRelative, "uses character draw order");
            var shade = new ColorRect { Color = new Color(0,0,0,.9f), Size = new Vector2(1024,600) };
            AddChild(shade);
            Verify(shade.IsGreaterThan(cap) && shade.ZIndex == cap.ZIndex, "later pause overlay sorts above hat");
            shade.QueueFree();
            var before = cap.GlobalPosition;
            b.Visuals.SpineBody.Head += new Vector2(-14,8);
            await WaitPoll();
            Verify(cap.GlobalPosition.IsEqualApprox(before+new Vector2(-14,8)), "head motion");
            // Preserve a scaled, mirrored teammate's exact canvas pose.
            var testHat = new HatSprite();
            var actor = new Node2D { Position = new Vector2(230,90), Rotation = .38f, Scale = new Vector2(-.65f,.7f) };
            AddChild(actor);
            var box = new Rect2(300,120,100,150);
            var head = new Transform2D(.22f,new Vector2(350,150));
            testHat.Place(actor,box,head,new Fit(0,0,0,60));
            var remote = Hat(actor)!;
            var frame = remote.GlobalTransform;
            Verify(frame.Determinant()>0 && frame.X.Normalized().IsEqualApprox(Vector2.FromAngle(.22f)), "letters upright on mirrored teammate");
            Verify(Mathf.IsEqualApprox(frame.X.Length()*remote.Texture.GetWidth(),70.8f), "no double scaling");
            var hem = frame * (new Vector2(.5f,.965f)*remote.Texture.GetWidth());
            Verify(hem.IsEqualApprox(head.Origin), "teammate hem matches head anchor");
            testHat.Clear();
            actor.QueueFree();
            live.For("66").DamageDealt = 19; Changed();
            await WaitPoll();
            Verify(Hat(a)!=null && Hat(b)==null,"live transfer");
            cap = Hat(a)!;
            before = cap.GlobalPosition;
            a.Position += new Vector2(20,0);
            await WaitPoll();
            Verify(cap.GlobalPosition.IsEqualApprox(before+new Vector2(20,0)), "fallback tracks hitbox");
            live.For("55").DamageDealt = 7; Changed();
            await WaitPoll();
            Verify(Hat(a)==null && Hat(b)==null, "tie");
            live.For("55").DamageDealt = 2; Changed();
            await WaitPoll();
            a.Entity.IsDead = true;
            await WaitPoll();
            Verify(Hat(a)==null && Hat(b)==null,"dead target hidden");
            a.Entity.IsDead = false;
            await WaitPoll();
            Verify(Hat(a)!=null,"revived");
            Set("_combat",null);
            await WaitPoll();
            Verify(Hat(a)==null && Hat(b)==null, "meter disconnected");
            Set("_combat",live);
            await WaitPoll();
            Verify(Hat(a)!=null,"same fight resync");
            var fresh = new CombatLog { Result = "in progress" };
            fresh.For("55").DamageDealt = 1;
            fresh.For("66").DamageDealt = 0;
            var restarted = new RunLog();
            restarted.Combats.Add(fresh);
            Set("_run",restarted);
            Set("_combat",fresh);
            await WaitPoll();
            Verify(Hat(b)!=null && Hat(a)==null, "new fight replaces cache and includes zero");
            fresh.Players.Remove("55");
            Changed();
            await WaitPoll();
            Verify(Hat(b)==null && Hat(a)==null,"missing player hides hat");
            fresh.For("55").DamageDealt = 2;
            Changed();
            await WaitPoll();
            Verify(Hat(b)!=null,"roster restored");
            CombatManager.Instance.IsOverOrEnding = true;
            await WaitPoll();
            Verify(Hat(a)==null && Hat(b)==null, "room cleanup");
            GD.Print($"PASS: {_checks} Godot scene checks");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PrintErr(ex.ToString()); GetTree().Quit(1); }
    }
}
