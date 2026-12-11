using LongYinPreferences;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(ExploreMapReveal.RevealMap), "Explore Map Reveal", "1.0.0", "Explore Map Reveal")]

namespace ExploreMapReveal;

public sealed class RevealMap : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("ExploreMapReveal");
        var generate = AccessTools.DeclaredMethod(typeof(ExploreController), nameof(ExploreController.GenerateExplorePanel));
        HarmonyInstance.Patch(generate, postfix: new HarmonyMethod(typeof(RevealMap), nameof(RevealGeneratedMap)));
    }

    private static void RevealGeneratedMap(ExploreController __instance, ExplorePanelData __0)
    {
        if (!Enabled) return;
        if (__0 == null || __instance.explorePanelData?.Pointer != __0.Pointer || __instance.gridPool?.Count is not > 0)
            return;

        __instance.SeeAllTile();
        __instance.needRefreshExploreRate = true;
    }
}
