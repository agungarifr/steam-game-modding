using LongYinPreferences;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(LongYinMods.NpcMartialLessons), "NPC Martial Lessons", "1.0.0", "Long Yin Mods")]

namespace LongYinMods;

public sealed class NpcMartialLessons : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("NpcMartialLessons");
        var controller = typeof(PlotController);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(PlotController.ShowHeroInteractUI)),
            prefix: new HarmonyMethod(typeof(NpcMartialLessons), nameof(BeforeInteraction)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, nameof(PlotController.ShowPlot)),
            prefix: new HarmonyMethod(typeof(NpcMartialLessons), nameof(BeforePlot)));
        foreach (var lesson in new[] { nameof(PlotController.StudySkillWithNPCSure), nameof(PlotController.StudyNewSkillWithNPCSure) })
            HarmonyInstance.Patch(AccessTools.DeclaredMethod(controller, lesson),
                prefix: new HarmonyMethod(typeof(NpcMartialLessons), nameof(RememberTeacher)),
                postfix: new HarmonyMethod(typeof(NpcMartialLessons), nameof(AfterLesson)));
    }

    private static void BeforeInteraction(HeroData __0) => MakeLessonsAvailable(__0);
    private static void BeforePlot(PlotController __instance) => MakeLessonsAvailable(Enabled ? __instance.targetInteractHero : null);
    private static void RememberTeacher(PlotController __instance, out HeroData __state) => __state = Enabled ? __instance.targetInteractHero : null;
    private static void AfterLesson(HeroData __state) => MakeLessonsAvailable(__state);

    private static void MakeLessonsAvailable(HeroData teacher)
    {
        if (!Enabled || teacher == null || teacher.heroID == 0) return;
        var remaining = teacher.playerInteractionTimeData?.playerInteractTimeList;
        if (remaining == null) return;
        void Refill(PlayerInteractionTimeType interaction)
        {
            int minimum = (int)Prefs.Lessons.Value;
            int index = (int)interaction;
            if (index < remaining.Count && remaining[index] < minimum)
                remaining[index] = minimum;
        }
        Refill(PlayerInteractionTimeType.StudySkillTime);
        Refill(PlayerInteractionTimeType.StudyNewSkillTime);
    }
}
