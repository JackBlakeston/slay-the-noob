// Test-only stand-ins for game objects. Real Godot nodes, textures, input and scene tree.
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace MegaCrit.Sts2.Core.Modding
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ModInitializerAttribute : Attribute { public ModInitializerAttribute(string name) {} }
}

namespace MegaCrit.Sts2.Core.Combat
{
    public sealed class Creature { public bool IsDead { get; set; } }
    public sealed record Player(ulong NetId, Creature Creature) { public CharacterStub Character { get; } = new(); public CombatState RunState => CombatManager.Instance.State; }
    public class CharacterStub { public CharacterStub Id => this; public string Entry => "IRONCLAD"; }
    public sealed class CombatState { public List<Player> Players { get; } = []; }
    public sealed class CombatManager
    {
        public static CombatManager Instance { get; } = new();
        public bool IsInProgress { get; set; } = true;
        public bool IsOverOrEnding { get; set; }
        public CombatState State { get; set; } = new();
        public CombatState DebugOnlyGetState() => State;
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Rooms
{
    public class NCombatRoom
    {
        public static NCombatRoom Instance { get; } = new();
        public Dictionary<Creature, NCreature> Nodes = new();
        public NCreature? GetCreatureNode(Creature who) => Nodes.GetValueOrDefault(who);
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Combat
{
    public sealed class SpineStub
    {
        public Vector2? Head;
        public Transform2D? GetGlobalBoneTransform(string name) =>
            name == "Head" && Head.HasValue ? new Transform2D(0, Head.Value) : null;
    }
    public sealed class VisualsStub { public SpineStub SpineBody { get; } = new(); }
    public partial class NCreature : Control
    {
        public bool HasSpineAnimation => Visuals.SpineBody.Head.HasValue;
        public VisualsStub Visuals { get; } = new();
        public Creature Entity { get; } = new();
        public bool IsPlayingDeathAnimation { get; set; }
        public Control Hitbox => this;
    }
}

namespace MegaCrit.Sts2.Core.Nodes.Rooms
{
    public partial class NRestSiteRoom : Control
    {
        public static NRestSiteRoom? Instance { get; set; }
        public List<RestSite.NRestSiteCharacter> Characters { get; } = [];
    }
}

namespace MegaCrit.Sts2.Core.Nodes.RestSite
{
    public partial class NRestSiteCharacter : Node2D
    {
        public Player Player { get; set; } = null!;
        public Control Hitbox { get; } = new();
    }
}

namespace MegaCrit.Sts2.Core.Bindings.MegaSpine
{
    public sealed class MegaSprite(Node2D node)
    {
        public Transform2D? GetGlobalBoneTransform(string name) =>
            name == "head" ? node.GlobalTransform : null;
    }
}

namespace MegaCrit.Sts2.Core.Saves
{
    public sealed class SaveManager
    {
        public static SaveManager Instance { get; } = new();
        public SaveManager SettingsSave => this;
        public float VolumeMaster { get; set; } = 1;
        public float VolumeSfx { get; set; } = 1;
    }
}
