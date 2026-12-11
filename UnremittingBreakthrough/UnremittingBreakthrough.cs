using LongYinPreferences;
using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(UnremittingBreakthrough.ScoreMod), "Unremitting Breakthrough Score", "1.0.0", "Breakthrough Mods")]

namespace UnremittingBreakthrough;

public sealed class ScoreMod : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    const int Relentless = 2;
    const string DayLabel = "消耗天数 ";
    [ThreadStatic] static bool renderingRelentless;
    volatile bool refreshRequested;

    static bool OverrideDays(BreakThroughController controller) =>
        Enabled && controller && controller.breakThroughType == Relentless && controller.targetSkill != null;

    static int TargetMode => (int)Prefs.Mode.Value;
    static float Score => Prefs.Score.Value;

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("UnremittingBreakthrough");
        toggle.OnEntryValueChanged.Subscribe((_, _) => refreshRequested = true);
        Prefs.Entry("RelentlessDays", 0).OnEntryValueChanged.Subscribe((_, _) => refreshRequested = true);
        var controller = typeof(BreakThroughController);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(BreakThroughController.GetCostTime)),
            prefix: Hook(nameof(TimeCost)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(WorkingUIController), nameof(WorkingUIController.StartWorking),
            new[] { typeof(string), typeof(int), typeof(string), typeof(string), typeof(string), typeof(string) }),
            prefix: Hook(nameof(WorkDuration)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(LTLocalization), nameof(LTLocalization.SetText),
            new[] { typeof(UnityEngine.UI.Text), typeof(string) }), prefix: Hook(nameof(PreviewDayLabel)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(BreakThroughController.GetTotalScore)),
            prefix: Hook(nameof(TotalScore)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(BreakThroughController.GetMaxRareLv)),
            prefix: Hook(nameof(RewardTier)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(BreakThroughController.RefreshExtraRateInfo)),
            prefix: Hook(nameof(BeginPreview)), finalizer: Hook(nameof(EndPreview)));
    }

    private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(ScoreMod), name);

    public override void OnUpdate()
    {
        if (!refreshRequested) return;
        refreshRequested = false;
        var controller = BreakThroughController._instance;
        if (controller && controller.breakThroughPanel && controller.breakThroughPanel.activeInHierarchy &&
            controller.targetSkill != null) controller.RefreshExtraRateInfo();
    }

    private static bool TimeCost(BreakThroughController __instance, ref int __result)
    {
        if (!OverrideDays(__instance)) return true;
        __result = (int)Prefs.BreakDays.Value;
        return false;
    }

    private static void WorkDuration(ref int __1, string __4)
    {
        // The button inlines GetCostTime and uses this six-argument overload on both payment paths.
        if (__4 == nameof(PlotController.RealStartBreakThrough) && OverrideDays(BreakThroughController._instance))
            __1 = (int)Prefs.BreakDays.Value;
    }

    private static void PreviewDayLabel(ref string __1)
    {
        // RefreshExtraRateInfo sends this source text to the localizer before appending any money cost.
        if (renderingRelentless && __1?.StartsWith(DayLabel, StringComparison.Ordinal) == true)
            __1 = DayLabel + (int)Prefs.BreakDays.Value;
    }

    private static bool TotalScore(BreakThroughController __instance, ref float __result)
    {
        if (!Enabled || __instance.breakThroughType != TargetMode) return true;
        __result = Score;
        return false;
    }

    private static bool RewardTier(BreakThroughController __instance, ref float __result)
    {
        if (!Enabled || __instance.breakThroughType != TargetMode) return true;
        // This build inlines the total in the reward calculation. The native tier
        // is clamp(score / (100 * 2^skillRarity), 0, 5). MinScore is 50 * 2^skillRarity.
        __result = Math.Clamp(Score / (2f * __instance.GetMinScore()), 0f, 5f);
        return false;
    }

    private sealed record Preview(float Base, float Medicine, float Food, float Book);

    private static void BeginPreview(BreakThroughController __instance, out (bool Rendering, Preview Score) __state)
    {
        __state = (renderingRelentless, null);
        renderingRelentless = OverrideDays(__instance);
        if (!Enabled || __instance.breakThroughType != TargetMode || __instance.targetSkill == null) return;

        // The panel inlines the sum for the integer label, colour and button threshold.
        // Keep its own efficiency percentage and restore all inputs after it renders.
        float rate = __instance.GetScoreRate();
        if (rate <= 0f || !float.IsFinite(rate)) return;
        __state.Score = new Preview(__instance.baseScore, __instance.medScore, __instance.foodScore, __instance.bookScore);
        __instance.baseScore = Score / rate;
        __instance.medScore = 0;
        __instance.foodScore = 0;
        __instance.bookScore = 0;
    }

    private static void EndPreview(BreakThroughController __instance, (bool Rendering, Preview Score) __state)
    {
        renderingRelentless = __state.Rendering;
        if (__state.Score == null) return;
        __instance.baseScore = __state.Score.Base;
        __instance.medScore = __state.Score.Medicine;
        __instance.foodScore = __state.Score.Food;
        __instance.bookScore = __state.Score.Book;
    }
}
