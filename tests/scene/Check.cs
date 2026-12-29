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
            CheckSaveProfiles();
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
            Set("_combat", null);
            fresh.Result = "won";
            Changed();
            await CheckRestSite(fresh);
            GD.Print($"PASS: {_checks} Godot scene checks");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PrintErr(ex.ToString()); GetTree().Quit(1); }
    }

    private async Task CheckRestSite(CombatLog fight)
    {
        var room = new NRestSiteRoom { Size = new Vector2(820, 600) };
        var left = new SeatView(1, 264, 504);
        var right = new SeatView(-1, 264, 504);
        Verify(left.Point(0,1,197).X > 100 && right.Point(0,1,197).X < 100,
            "door hardware faces the campfire");
        Verify(left.Across.Y < 0 && right.Across.Y > 0, "opposite rail slopes");
        Verify(SeatView.Facing(410,410,200) == 0, "center seat is neutral");
        foreach (float turn in new[] { -1f, -.6f, 0f, .6f, 1f })
        {
            var view = new SeatView(turn, 160, 360);
            Verify(Mathf.IsEqualApprox(Mathf.Abs(view.Forward.X) + view.Across.X, 94),
                "yaw stays inside seat width");
            Verify(view.Depth <= 34.001f && view.Forward.Y > 0, "bounded floor depth");
        }
        NRestSiteRoom.Instance = room;
        AddChild(room);
        var players = CombatManager.Instance.State.Players;
        foreach (var player in players)
        {
            var actor = new MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter
            {
                Player = player,
                Position = new Vector2(player.NetId == 55 ? 180 : 620, 250),
            };
            actor.Hitbox.Size = new Vector2(130, 170);
            actor.AddChild(actor.Hitbox);
            room.Characters.Add(actor);
            room.AddChild(actor);
        }
        var a = room.Characters[0];
        var b = room.Characters[1];
        b.Scale = new Vector2(-.8f, .8f);
        await WaitPoll();
        Verify(Hat(a) == null && Hat(b) != null, "rest uses completed encounters");
        Verify(Hat(b)!.GlobalTransform.X.Y < 0 && Hat(b)!.GlobalTransform.Determinant() > 0,
            "right hat leans inward without reversing text");
        var cage = b.GetNode<Node2D>("CageFront");
        var shadow = b.GetNode<Node2D>("CageShadow");
        var floor = shadow.GlobalPosition;
        Verify(b.GetNode<Node2D>("CageBack").ShowBehindParent, "rear bars");
        Verify(cage.GlobalTransform.Determinant() > 0, "upright cage");
        Verify(cage.GlobalPosition.Y < 0, "cage starts above the actor");
        Verify(!b.GetChildren().Any(child => child is Control && child != b.Hitbox), "cosmetic adds no controls");
        await WaitPoll();
        await WaitPoll();
        Verify(b.HasNode("CageFront/CageClang"), "impact plays clang");
        await WaitPoll();
        var landed = cage.GlobalPosition;
        var box = new Rect2(516, 250, 104, 136);
        Verify(Mathf.IsEqualApprox((cage.GlobalTransform * new Vector2(100,300)).X,
            box.GetCenter().X), "centered on reflected hitbox");
        Verify(shadow.GlobalPosition.IsEqualApprox(floor) && landed.IsEqualApprox(floor), "stationary shadow");
        Verify((cage.GlobalTransform * new Vector2(100,260)).Y < box.End.Y &&
            (cage.GlobalTransform * new Vector2(100,294)).Y > box.End.Y, "base surrounds feet");
        b.Position += new Vector2(-40, 4);
        await WaitPoll();
        // Turning changes the projected footprint. Its contact point, not the
        // top-left corner of the drawing canvas, tracks the moved hitbox.
        var moved = box.GetCenter().X - 40;
        var movedView = new SeatView(SeatView.Facing(moved, 410, 820 * .24f),
            box.Size.X * 1.10f, box.Size.Y * 1.80f);
        var foot = cage.GlobalTransform * new Vector2(100, 260 + movedView.Depth * .45f);
        Verify(foot.IsEqualApprox(new Vector2(moved, box.End.Y + 4)), "cage follows layout");
        Verify(shadow.GlobalTransform.IsEqualApprox(cage.GlobalTransform), "shadow tracks seat turn");
        await WaitPoll();
        await WaitPoll();
        Verify(!b.HasNode("CageFront/CageClang"), "one shot finished");
        fight.For("66").DamageDealt = 2;
        Changed();
        await WaitPoll();
        Verify(!b.HasNode("CageFront") && !b.HasNode("CageBack") && !b.HasNode("CageShadow") && Hat(b) == null, "tie clears all");
        fight.For("66").DamageDealt = 8;
        Changed();
        await WaitPoll();
        Verify(a.HasNode("CageFront") && Hat(a) != null && Hat(b) == null, "rest target switched");
        Verify(Hat(a)!.GlobalTransform.X.Y > 0, "left hat leans inward");
        a.Position += new Vector2(330, 0);
        await WaitPoll();
        Verify(Hat(a)!.GlobalTransform.X.Y < 0, "same wearer tracks a seat change");
        a.Position -= new Vector2(330, 0);
        fight.Players.Remove("55");
        Changed();
        await WaitPoll();
        Verify(!a.HasNode("CageFront") && !b.HasNode("CageFront"), "missing scores");
        players.RemoveAt(1);
        room.Characters.Remove(b);
        b.QueueFree();
        await WaitPoll();
        Verify(Hat(a) == null, "solo hidden");
        MegaCrit.Sts2.Core.Saves.SaveManager.Instance.VolumeSfx = 0;
        Keys(true);
        await WaitPoll();
        Keys(false);
        Verify(Hat(a) != null && a.HasNode("CageFront"), "manual preview at rest");
        await WaitPoll();
        await WaitPoll();
        Verify(!a.HasNode("CageFront/CageClang"), "muted landing");
        NRestSiteRoom.Instance = null;
        await WaitPoll();
        Verify(a.GetChildCount() == 1, "exit cleanup");
        room.QueueFree();
    }
}
