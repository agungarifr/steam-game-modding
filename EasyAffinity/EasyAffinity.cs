using LongYinPreferences;
using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(EasyAffinity.AffinityMod), "Easy Affinity", "1.0.0", "Affinity Mods")]

namespace EasyAffinity;

public sealed class AffinityMod : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    private static float Maximum => Prefs.Favor.Value;
    [ThreadStatic] private static IntPtr giftRecipient;

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("EasyAffinity");
        var hero = typeof(HeroData);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(PlotController), nameof(PlotController.GiveGiftWithNPCSure)),
            prefix: Hook(nameof(BeginGift)), finalizer: Hook(nameof(EndGift)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(hero, nameof(HeroData.GetItem), new[] { typeof(ItemData), typeof(bool) }),
            postfix: Hook(nameof(AfterReceipt)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(hero, nameof(HeroData.ChangeFavor)), prefix: Hook(nameof(AllowChange)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(hero, nameof(HeroData.SetFavor)), prefix: Hook(nameof(AllowSet)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(hero, nameof(HeroData.SetMeetFavor)), prefix: Hook(nameof(ProtectMeeting)));
    }

    private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(AffinityMod), name);

    private static bool IsFull(HeroData npc) =>
        npc.heroID != 0 && npc.haveMeet && npc.favor >= Maximum;

    private static void BeginGift(PlotController __instance, out IntPtr __state)
    {
        __state = giftRecipient;
        giftRecipient = Enabled ? __instance.targetInteractHero?.Pointer ?? IntPtr.Zero : IntPtr.Zero;
    }

    private static void EndGift(IntPtr __state) => giftRecipient = __state;

    // This overload receives the actual item after the player gives it up. Preview,
    // cancellation, NPC-to-player gifts and unrelated inventory changes never qualify.
    private static void AfterReceipt(HeroData __instance, ItemData __0)
    {
        if (!Enabled) return;
        if (giftRecipient != __instance.Pointer) return;
        giftRecipient = IntPtr.Zero;
        if (__instance.heroID == 0 || __0 == null || !__instance.HaveHobby(__0) || IsFull(__instance)) return;

        if (__instance.haveMeet) __instance.SetFavor(Maximum, true);
        else __instance.SetMeetFavor(true, Maximum);
        __instance.heroDetailDirty = true;
    }

    private static bool AllowChange(HeroData __instance, float __0, float __3)
    {
        if (!Enabled || !IsFull(__instance) || __0 == 0f) return true;
        // A zero forceRate asks the game to calculate the multiplier itself.
        float rate = __3 == 0f ? __instance.GetFavorRate(__0) : __3;
        return __0 * rate >= 0f;
    }

    private static bool AllowSet(HeroData __instance, float __0) =>
        !Enabled || !IsFull(__instance) || __0 >= __instance.favor;

    private static void ProtectMeeting(HeroData __instance, ref float __1)
    {
        if (!Enabled) return;
        // SetMeetFavor writes directly, including when a plot recomputes starting favor.
        if (IsFull(__instance) && __1 < __instance.favor) __1 = __instance.favor;
    }
}
