using CombatStats;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace SlayTheNoob;

// CombatStats 0.9.7 overrides this getter only when it is the sole loaded mod.
// Preserve its meter-only profile when this cosmetic is the sole addition.
internal static class MeterSaveCompatibility
{
    internal static void Install()
    {
        var getter = AccessTools.PropertyGetter(typeof(UserDataPathProvider),
            nameof(UserDataPathProvider.IsRunningModded));
        if (getter is null) return;
        var meterPatch = typeof(Tracker).Assembly.GetType("CombatStats.SavePathPatch");
        if (meterPatch is null) return;
        var patches = Harmony.GetPatchInfo(getter);
        if (patches is null || !patches.Prefixes.Any(p =>
            p.PatchMethod.DeclaringType == meterPatch)) return;

        new Harmony("SlayTheNoob.MeterSaveCompatibility").Patch(getter,
            postfix: new HarmonyMethod(typeof(MeterSaveCompatibility), nameof(KeepMeterProfile)));
    }

    private static void KeepMeterProfile(ref bool __result)
    {
        if (!__result) return;
        bool meter = false;
        bool hat = false;
        foreach (var mod in ModManager.GetLoadedMods())
        {
            if (mod.manifest is not { affectsGameplay: false } manifest) return;
            switch (manifest.id)
            {
                case "CombatStats" when !meter:
                    meter = true;
                    break;
                case "SlayTheNoob" when !hat:
                    hat = true;
                    break;
                default:
                    return;
            }
        }
        if (meter && hat) __result = false;
    }
}
