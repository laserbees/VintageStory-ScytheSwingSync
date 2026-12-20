using HarmonyLib;
using Vintagestory.API.Common;

namespace LaserbeesScythe;

public class ScytheModSystem : ModSystem
{
    public const string HarmonyId = "laserbees.scythe";
    private Harmony harmony;

    public override void Start(ICoreAPI api)
    {
        // In singleplayer the client and server share one process, so patch only once.
        if (Harmony.HasAnyPatches(HarmonyId)) return;
        harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(ScytheModSystem).Assembly);
        api.Logger.Notification("[ScytheSwingSync] Patched scythe swing timing.");
        if (Scythe_OnBlockBrokenWith_Patch.CoveredOverrides.Count > 0)
        {
            api.Logger.Notification("[ScytheSwingSync] Same-kind filter also covers modded scythes: " + string.Join(", ", Scythe_OnBlockBrokenWith_Patch.CoveredOverrides));
        }
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(HarmonyId);
    }
}
