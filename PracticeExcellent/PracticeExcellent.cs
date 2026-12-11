using LongYinPreferences;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(LongYinMods.PracticeExcellent), "Practice Excellent", "1.2.0", "Long Yin Mods")]

namespace LongYinMods;

public sealed class PracticeExcellent : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("PracticeExcellent");
        // Every attack/dodge/unique/internal session settles through this one
        // method: each Finish* coroutine passes its controller's totalExp here,
        // and the death, stop and timeout paths all reach it. Overriding the
        // argument is the only place the session score is read.
        HarmonyInstance.Patch(
            AccessTools.DeclaredMethod(typeof(StudySkillController), nameof(StudySkillController.FinishStudySkill)),
            prefix: new HarmonyMethod(typeof(PracticeExcellent), nameof(ForceScore)));
        // Practice asks the skill for its day cost twice: the confirm dialog and
        // WorkingUIController.StartWorking(dayNum). Zero is a value the work panel
        // already supports - it prints "完" and skips the ChangeHour(24) day loop.
        HarmonyInstance.Patch(
            AccessTools.DeclaredMethod(typeof(KungfuSkillLvData), nameof(KungfuSkillLvData.StudyDayCost)),
            prefix: new HarmonyMethod(typeof(PracticeExcellent), nameof(ForceDays)));
        PatchFinish(typeof(StudyAttackSkillController), nameof(StudyAttackSkillController.FinishStudyFightSkill), nameof(FinishAttack));
        PatchFinish(typeof(StudyDodgeSkillController), nameof(StudyDodgeSkillController.FinishStudyDodgeSkill), nameof(FinishDodge));
        PatchFinish(typeof(StudyUniqueSkillController), nameof(StudyUniqueSkillController.FinishStudyUniqueSkill), nameof(FinishUnique));
        PatchFinish(typeof(StudyInternalSkillController), nameof(StudyInternalSkillController.FinishStudyInternalSkill), nameof(FinishInternal));
    }

    private void PatchFinish(System.Type controller, string method, string prefix)
    {
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, method),
            prefix: new HarmonyMethod(typeof(PracticeExcellent), prefix));
    }

    // The finished-session rubric awards Excellent for one or two hits, Perfect for zero.
    private static int ExcellentHitCount => (int)Prefs.Hits.Value;

    private static void ForceScore(ref float expNum)
    {
        if (!Enabled) return;
        expNum = Prefs.PracticeScore.Value;
    }

    private static bool ForceDays(ref int __result)
    {
        if (!Enabled) return true;
        __result = (int)Prefs.PracticeDays.Value;
        return false;
    }

    private static void FinishAttack(StudyAttackSkillController __instance, ref StudySkillResult __0)
    {
        if (!Enabled) return;
        __instance.hit = ExcellentHitCount;
        __0 = StudySkillResult.Finished;
    }

    private static void FinishDodge(StudyDodgeSkillController __instance, ref StudySkillResult __0)
    {
        if (!Enabled) return;
        __instance.hit = ExcellentHitCount;
        __0 = StudySkillResult.Finished;
    }

    private static void FinishUnique(StudyUniqueSkillController __instance, ref StudySkillResult __0)
    {
        if (!Enabled) return;
        __instance.hit = ExcellentHitCount;
        __0 = StudySkillResult.Finished;
    }

    private static void FinishInternal(ref StudyInternalResult __0)
    {
        if (!Enabled) return;
        __0 = StudyInternalResult.BigFinish;
    }
}
