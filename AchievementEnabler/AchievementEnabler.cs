using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(AchievementEnabler.Mod), "Achievement Enabler", "1.0.0", "Pen")]

namespace AchievementEnabler;

public sealed class Mod : MelonMod
{
    internal static MelonPreferences_Entry<bool> Enabled;
    private static bool reported;

    public override void OnInitializeMelon()
    {
        Enabled = MelonPreferences.CreateCategory("AchievementEnabler")
            .CreateEntry("Enabled", true, description: "Allow normal achievement progress on cheat-flagged saves. Restart after changing.");
        if (!Enabled.Value)
        {
            LoggerInstance.Msg("Disabled; original achievement behavior retained.");
            return;
        }
        var method = AccessTools.DeclaredMethod(typeof(GameDataController),
            nameof(GameDataController.ChangeAchStats), new[] { typeof(int), typeof(float) });
        if (method == null || method.ReturnType != typeof(void))
            throw new MissingMethodException("GameDataController.ChangeAchStats(int, float) changed; refusing to patch.");
        HarmonyInstance.Patch(method,
            prefix: new HarmonyMethod(typeof(Mod), nameof(BeforeProgress)),
            finalizer: new HarmonyMethod(typeof(Mod), nameof(AfterProgress)));
        LoggerInstance.Msg("Active: ChangeAchStats cheat-flag gate bypass only. Difficulty, relax mode, thresholds and Steam checks unchanged.");
    }

    internal sealed class Scope
    {
        internal WorldData World;
        internal bool Original;
    }

    // Let the ORIGINAL native method record the ORIGINAL gameplay delta.
    // No direct Steam calls, achievement loops, synthetic progress or save writes.
    internal static void BeforeProgress(out Scope __state)
    {
        __state = null;
        if (Enabled?.Value != true) return;
        var game = GameController.Instance;
        if (game == null) return;
        var world = game.worldData;
        if (world == null || !world.cheated) return;
        __state = new Scope { World = world, Original = world.cheated };
        world.cheated = false;
        if (!reported)
        {
            reported = true;
            MelonLogger.Msg("[Achievement Enabler] Cheat-flag bypass used for gameplay progress; Steam unlock not yet confirmed.");
        }
    }

    // Harmony finalizer runs on success AND exception. Restore the exact object,
    // even if another mod changed the current world reference during the call.
    internal static Exception AfterProgress(Exception __exception, Scope __state)
    {
        if (__state != null) __state.World.cheated = __state.Original;
        return __exception;
    }
}
