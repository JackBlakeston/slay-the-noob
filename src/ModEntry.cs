using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace SlayTheNoob;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    private static readonly RestSite Rest = new();
    private static readonly HatSprite Hat = new();
    private static readonly List<ulong> Roster = new();
    private static readonly string[] HeadNames = ["head", "Head", "HEAD"];
    private static CombatState? _combat;
    private static HatSession? _session;
    private static NCreature? _target;
    private static string? _bone;
    private static bool _pressed, _initialized;
    private static ulong _nextPoll;

    private static Fit? _fit;

    public static void Initialize()
    {
        if (_initialized) return;
        MeterSaveCompatibility.Install();
        _initialized = true;
        GD.Print("[SlayTheNoob] 0.3.3 loaded");
        if (Engine.GetMainLoop() is SceneTree scene)
            scene.ProcessFrame += Tick;
        else
            Callable.From(Attach).CallDeferred();
    }

    private static void Attach()
    {
        if (Engine.GetMainLoop() is SceneTree scene) scene.ProcessFrame += Tick;
        else GD.PushWarning("SlayTheNoob: no scene tree, disabled.");
    }

    private static void Tick()
    {
        try
        {
            var manager = CombatManager.Instance;
            var state = manager is { IsInProgress: true, IsOverOrEnding: false }
                ? manager.DebugOnlyGetState() : null;
            if (!ReferenceEquals(state, _combat))
            {
                ClearTarget();
                Meter.Reset();
                _combat = state;
                _session = state is null ? null : new HatSession();
                _pressed = false;
                _nextPoll = 0;
            }
            if (state is null)
            {
                Rest.Tick();
                return;
            }
            Rest.Clear();
            if (_session is null) return;
            bool chord = PreviewPressed();
            bool cycle = chord && !_pressed;
            _pressed = chord;
            ulong now = Time.GetTicksMsec();
            if (cycle || now >= _nextPoll)
            {
                _nextPoll = now + 100;
                Roster.Clear();
                foreach (var player in state.Players) Roster.Add(player.NetId);
                _session.Update(Roster, Roster.Count < 2 ? null : Meter.Read());
                if (cycle)
                {
                    _session.PreviewNext(Roster);
                    GD.Print(_session.Previewing ? "[SlayTheNoob] Preview" : "[SlayTheNoob] Automatic");
                }
                SelectTarget(state, _session.Wearer);
            }
            FollowTarget();
        }
        catch (Exception ex)
        {
            // A cosmetic must never abort a combat action or spam errors every frame.
            if (Engine.GetMainLoop() is SceneTree tree) tree.ProcessFrame -= Tick;
            ClearTarget();
            Rest.Clear();
            GD.PushWarning($"SlayTheNoob disabled: {ex.GetType().Name}: {ex.Message}");
        }
    }

    internal static bool PreviewPressed() =>
        Input.IsKeyPressed(Key.Ctrl) && Input.IsKeyPressed(Key.Shift) && Input.IsKeyPressed(Key.H);

    private static void SelectTarget(CombatState combat, ulong? id)
    {
        var player = id is ulong selected ? combat.Players.FirstOrDefault(p => p.NetId == selected) : null;
        var next = player is null ? null : NCombatRoom.Instance?.GetCreatureNode(player.Creature);
        if (ReferenceEquals(_target, next)) return;
        ClearTarget();
        _target = next;
        _fit = Fit.For(player?.Character.Id.Entry);
        if (next is { HasSpineAnimation: true } && next.Visuals?.SpineBody is { } spine)
        {
            foreach (var name in HeadNames)
            {
                if (spine.GetGlobalBoneTransform(name) is null) continue;
                _bone = name;
                break;
            }
        }
    }

    private static void FollowTarget()
    {
        if (_target is null) return;
        if (!GodotObject.IsInstanceValid(_target) || !_target.IsInsideTree() ||
            !_target.IsVisibleInTree() || _target.IsPlayingDeathAnimation ||
            _target.Entity.IsDead || !GodotObject.IsInstanceValid(_target.Hitbox))
        {
            ClearTarget();
            return;
        }
        Transform2D? head = _bone is null ? null :
            _target.Visuals?.SpineBody?.GetGlobalBoneTransform(_bone);
        Hat.Place(_target, _target.Hitbox.GetGlobalRect(), head, _fit);
    }

    private static void ClearTarget()
    {
        Hat.Clear();
        _target = null;
        _bone = null;
    }
}
