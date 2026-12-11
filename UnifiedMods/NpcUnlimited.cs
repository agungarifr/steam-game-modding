using HarmonyLib;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;

namespace LongYinControls;

// Guidance and teaching an NPC a new skill are monthly charges:
// ResetTime() seeds every interaction time with 1 (the sect guidance pool with
// 3) and the sure handlers decrement TeachTime/ForceTeachTime or
// TeachNewSkillTime/ForceTeachNewSkillTime. Refilling those counters right after
// each use keeps the option available without touching the affection gates, the
// skill choice or the reward itself - each use still pays out once.
internal static class NpcUnlimited
{
    private static MelonPreferences_Entry<bool> enabled;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        enabled = Prefs.Switch("NpcUnlimited");
        var controller = typeof(PlotController);
        foreach (var guidance in new[] { nameof(PlotController.TeachNPCSure), nameof(PlotController.TeachStudyingNpc), nameof(PlotController.ForceTeachNPCSure) })
            harmony.Patch(AccessTools.DeclaredMethod(controller, guidance),
                prefix: Hook(nameof(RememberHero)), postfix: Hook(nameof(AfterGuidance)));
        foreach (var teaching in new[] { nameof(PlotController.TeachNewSkillToNPCSure), nameof(PlotController.ForceTeachNewSkillToNPCSure) })
            harmony.Patch(AccessTools.DeclaredMethod(controller, teaching),
                prefix: Hook(nameof(RememberHero)), postfix: Hook(nameof(AfterTeaching)));
    }

    private static HarmonyMethod Hook(string name) => new(typeof(NpcUnlimited), name);

    private static void RememberHero(PlotController __instance, out HeroData __state) =>
        __state = enabled.Value ? __instance.targetInteractHero : null;

    private static void AfterGuidance(HeroData __state) =>
        Refill(__state, PlayerInteractionTimeType.TeachTime, PlayerInteractionTimeType.ForceTeachTime);

    private static void AfterTeaching(HeroData __state) =>
        Refill(__state, PlayerInteractionTimeType.TeachNewSkillTime, PlayerInteractionTimeType.ForceTeachNewSkillTime);

    private static void Refill(HeroData hero, PlayerInteractionTimeType first, PlayerInteractionTimeType second)
    {
        if (!enabled.Value || hero == null || hero.heroID == 0) return;
        var remaining = hero.playerInteractionTimeData?.playerInteractTimeList;
        if (remaining == null) return;
        int uses = (int)Prefs.NpcUses.Value;
        int a = (int)first;
        int b = (int)second;
        if (a < remaining.Count && remaining[a] < uses) remaining[a] = uses;
        if (b < remaining.Count && remaining[b] < uses) remaining[b] = uses;
    }
}
