using LongYinPreferences;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(LongYinMods.PlayerAcupointGuard), "Player Acupoint Guard", "1.0.0", "Long Yin Mods")]

namespace LongYinMods;

public sealed class PlayerAcupointGuard : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    private float nextRepair;

    private static HeroData Player()
    {
        var game = GameController._instance;
        var heroes = game ? game.worldData?.HerosDict : null;
        return heroes != null && heroes.TryGetValue(0, out var player) && player?.heroID == 0
            ? player : null;
    }

    private static HeroData Owner(PartPostureData state)
    {
        var player = Player();
        return player?.partPosture?.Pointer == state.Pointer ? player : null;
    }

    private static void ClearDamage(HeroData player, PartPostureData state)
    {
        var values = state?.partPosture;
        if (values == null) return;
        for (int i = 0; i < values.Count; i++) {
            if (values[i] == 0f) continue;
            values[i] = 0f;
            player.heroDetailDirty = true;
        }
    }

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("PlayerAcupointGuard");
        var type = typeof(PartPostureData);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(type, nameof(PartPostureData.ChangePosture)),
            prefix: new HarmonyMethod(typeof(PlayerAcupointGuard), nameof(BeforeChange)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(type, nameof(PartPostureData.GetChangePartStateResult)),
            postfix: new HarmonyMethod(typeof(PlayerAcupointGuard), nameof(AfterCombinedHit)));
    }

    private static bool BeforeChange(PartPostureData __instance)
    {
        if (!Enabled) return true;
        var player = Owner(__instance);
        if (player == null) return true;
        ClearDamage(player, __instance);
        return false;
    }

    private static void AfterCombinedHit(PartPostureData __instance, PartPostureData __result)
    {
        if (!Enabled) return;
        var player = Owner(__instance);
        if (player != null) ClearDamage(player, __result);
    }

    public override void OnLateUpdate()
    {
        // Loaded saves and direct list assignments can bypass both mutation methods.
        if (!Enabled || Time.unscaledTime < nextRepair) return;
        nextRepair = Time.unscaledTime + Prefs.Interval.Value;
        var player = Player();
        if (player != null) ClearDamage(player, player.partPosture);
    }
}
