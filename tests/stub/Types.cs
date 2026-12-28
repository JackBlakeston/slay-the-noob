// Minimum type identities used by the real meter's counters, test process only.
namespace MegaCrit.Sts2.Core.Entities.Creatures { public class Creature {} }
namespace MegaCrit.Sts2.Core.Entities.Players { public class Player {} }
namespace MegaCrit.Sts2.Core.Models {
    public class AbstractModel {}
    public class PowerModel : AbstractModel {}
    public class OrbModel : AbstractModel {}
    public class CardModel : AbstractModel {}
}
namespace MegaCrit.Sts2.Core.ValueProps { public enum ValueProp { None } }

namespace MegaCrit.Sts2.Core.Modding
{
    public enum ModManagerState { Loading, Loaded }
    public sealed class ModManifest
    {
        public string id;
        public bool affectsGameplay;
    }
    public sealed class Mod
    {
        public ModManifest manifest;
    }
    public static class ModManager
    {
        public static Mod[] Loaded = [];
        public static ModManagerState State => ModManagerState.Loaded;
        public static System.Collections.Generic.IEnumerable<Mod> GetLoadedMods() => Loaded;
    }
}

namespace MegaCrit.Sts2.Core.Saves
{
    public static class UserDataPathProvider
    {
        public static bool IsRunningModded
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            get => MegaCrit.Sts2.Core.Modding.ModManager.Loaded.Length > 0;
        }
    }
}

namespace MegaCrit.Sts2.Core.Logging
{
    public static class Log
    {
        public static void Warn(string message, int level) => throw new System.Exception(message);
    }
}
