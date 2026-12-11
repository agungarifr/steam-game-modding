using System;
using HarmonyLib;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;

namespace LongYinControls;

internal static class EmeiBonus
{
    private const int EmeiForceId = 14;
    private static MelonPreferences_Entry<bool> enabled;
    [ThreadStatic] private static bool buildingRewards;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        enabled = Prefs.Switch("EmeiBonus");
        var controller = typeof(BreakThroughController);
        harmony.Patch(AccessTools.DeclaredMethod(controller, nameof(BreakThroughController.StartShowBreakChoice)),
            prefix: Hook(nameof(EnterRewards)), finalizer: Hook(nameof(RestoreScope)));

        // Card count and score can query the same perk inside StartShowBreakChoice.
        foreach (string method in new[] { nameof(BreakThroughController.ChoiceNum), nameof(BreakThroughController.GetScoreRate) })
            harmony.Patch(AccessTools.DeclaredMethod(controller, method),
                prefix: Hook(nameof(SuspendRewards)), finalizer: Hook(nameof(RestoreScope)));

        harmony.Patch(AccessTools.DeclaredMethod(typeof(HeroData), nameof(HeroData.HaveForceFunction), new[] { typeof(int) }),
            postfix: Hook(nameof(AllowRewardBonus)));
    }

    private static HarmonyMethod Hook(string name) => new(typeof(EmeiBonus), name);

    private static void EnterRewards(out bool __state)
    {
        __state = buildingRewards;
        buildingRewards = enabled.Value;
    }

    private static void SuspendRewards(out bool __state)
    {
        __state = buildingRewards;
        buildingRewards = false;
    }

    private static void RestoreScope(bool __state) => buildingRewards = __state;

    private static void AllowRewardBonus(int __0, ref bool __result)
    {
        if (buildingRewards && __0 == EmeiForceId) __result = true;
    }
}
