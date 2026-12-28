using CombatStats;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;
using SlayTheNoob;

public partial class Check
{
    private void CheckSaveProfiles()
    {
        var meter = new Mod { manifest = new ModManifest { id = "CombatStats" } };
        var hat = new Mod { manifest = new ModManifest { id = "SlayTheNoob" } };
        ModManager.Loaded = [meter, hat];
        MeterSaveCompatibility.Install();
        Verify(UserDataPathProvider.IsRunningModded, "no override without meter patch");

        // Exercise the real 0.9.7 prefix against an isolated path selector. It caches
        // the first roster, so simulate a fresh launch for the second configuration.
        var patch = typeof(Tracker).Assembly.GetType("CombatStats.SavePathPatch");
        if (patch is null) throw new InvalidOperationException("Profile tests require Damage Meter 0.9.7");
        var harmony = new Harmony("SlayTheNoob.Tests.Meter");
        harmony.CreateClassProcessor(patch).Patch();
        ModManager.Loaded = [meter];
        Verify(!UserDataPathProvider.IsRunningModded, "meter-only profile");
        AccessTools.Field(patch, "_onlyThisMod")?.SetValue(null, null);
        ModManager.Loaded = [meter, hat];
        if (AccessTools.Field(patch, "_onlyThisMod") != null)
            Verify(UserDataPathProvider.IsRunningModded, "reproduced meter 0.9.7 profile switch");
        SlayTheNoob.ModEntry.Initialize();
        Verify(!UserDataPathProvider.IsRunningModded, "pair preserves meter-only profile");
        ModManager.Loaded = [hat, meter];
        Verify(!UserDataPathProvider.IsRunningModded, "reversed load order");
        hat.manifest.affectsGameplay = true;
        Verify(UserDataPathProvider.IsRunningModded, "gameplay flag respected");
        hat.manifest.affectsGameplay = false;
        ModManager.Loaded = [meter, hat, new Mod { manifest = new ModManifest { id = "Third" } }];
        Verify(UserDataPathProvider.IsRunningModded, "third mod retains original decision");
        ModManager.Loaded = [hat];
        Verify(UserDataPathProvider.IsRunningModded, "missing dependency retains original decision");
    }
}
