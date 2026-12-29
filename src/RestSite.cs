using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace SlayTheNoob;

internal sealed class RestSite
{
    private readonly HatSprite _hat = new();
    private readonly Cage _cage = new();
    private readonly List<ulong> _ids = new();
    private NRestSiteRoom? _room;
    private NRestSiteCharacter? _wearer;
    private HatSession _session = new();
    private Node2D? _body;
    private MegaSprite? _rig;
    private string? _bone;
    private bool _pressed;
    private bool _disabled;
    private ulong _nextPoll;
    private ulong _nextRigSearch;

    public void Tick()
    {
        if (_disabled) return;
        try
        {
            var room = NRestSiteRoom.Instance;
            if (!GodotObject.IsInstanceValid(room) || !room!.IsInsideTree() ||
                room.IsQueuedForDeletion())
            {
                Clear();
                return;
            }
            if (_room != room)
            {
                Clear();
                _room = room;
                _session = new HatSession();
                _nextPoll = 0;
            }
            if (!room.IsVisibleInTree()) return;
            ulong now = Time.GetTicksMsec();
            bool pressed = ModEntry.PreviewPressed();
            bool cycle = pressed && !_pressed;
            _pressed = pressed;
            if (cycle || now >= _nextPoll)
            {
                _nextPoll = now + 150;
                Select(room, cycle);
            }
            if (_wearer is not { } target) return;
            if (!GodotObject.IsInstanceValid(target) || !target.IsInsideTree() ||
                target.IsQueuedForDeletion() || !GodotObject.IsInstanceValid(target.Hitbox))
            {
                Detach();
                return;
            }
            if (!target.IsVisibleInTree()) return;
            var hitbox = target.Hitbox;
            var box = hitbox.GetGlobalTransform() * new Rect2(Vector2.Zero, hitbox.Size);
            if (!box.IsFinite() || !box.HasArea() || target.GlobalTransform.Determinant() == 0) return;
            var head = Head(target, now);
            // Use canvas coordinates, independent of player order, camera scale and mirroring.
            var bounds = room.GetGlobalTransform() * new Rect2(Vector2.Zero, room.Size);
            if (bounds.Size.X <= 0) bounds = room.GetViewportRect();
            float facing = SeatView.Facing(box.GetCenter().X, bounds.GetCenter().X, bounds.Size.X * .24f);
            _hat.Place(target, box, head, null, facing);
            _cage.Place(target, box, now, facing);
        }
        catch (Exception ex)
        {
            _disabled = true;
            Clear();
            GD.PushWarning($"SlayTheNoob rest sites disabled: {ex.Message}");
        }
    }

    private void Select(NRestSiteRoom room, bool cycle)
    {
        var characters = room.Characters;
        if (characters is not { Count: > 0 } || characters[0]?.Player?.RunState is not { } run)
        {
            Detach();
            return;
        }
        // Rank the whole party even while a character is loading or temporarily hidden.
        _ids.Clear();
        foreach (var player in run.Players) _ids.Add(player.NetId);
        _session.Update(_ids, _ids.Count < 2 ? null : Meter.AtRest());
        if (cycle) _session.PreviewNext(_ids);
        NRestSiteCharacter? next = null;
        if (_session.Wearer is ulong id)
            foreach (var character in characters)
                if (GodotObject.IsInstanceValid(character) && character.Player?.NetId == id)
                {
                    next = character;
                    break;
                }
        if (_wearer == next) return;
        Detach();
        _wearer = next;
    }

    private Transform2D? Head(NRestSiteCharacter target, ulong now)
    {
        // Rest poses use their own rigs. Avoid touching the game's private spine helpers.
        if (GodotObject.IsInstanceValid(_body) && _body!.IsVisibleInTree())
            return _rig!.GetGlobalBoneTransform(_bone!);
        if (now < _nextRigSearch) return null;
        _nextRigSearch = now + 500;
        foreach (var child in target.FindChildren("*", "SpineSprite", true, false))
        {
            if (child is not Node2D node || !node.IsVisibleInTree()) continue;
            var sprite = new MegaSprite(node);
            foreach (var name in new[] { "head", "Head", "HEAD" })
            {
                if (sprite.GetGlobalBoneTransform(name) is not { } pose) continue;
                _body = node;
                _rig = sprite;
                _bone = name;
                return pose;
            }
        }
        return null;
    }

    private void Detach()
    {
        if (_wearer is null) return;
        _hat.Clear();
        _cage.Clear();
        _body = null;
        _rig = null;
        _bone = null;
        _wearer = null;
        _nextRigSearch = 0;
    }

    public void Clear()
    {
        if (_room is null) return;
        Detach();
        Meter.Reset();
        _room = null;
        _pressed = false;
    }
}
