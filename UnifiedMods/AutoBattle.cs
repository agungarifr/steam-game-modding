using System;
using HarmonyLib;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;
using TeamEntry = Il2Cpp.BattleController._TeamEnterBattleField_d__161;

namespace LongYinControls;

internal static class AutoBattle
{
    private static MelonPreferences_Entry<bool> enabled;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        enabled = Prefs.Switch("AutoBattle");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(TeamEntry), nameof(TeamEntry.MoveNext)),
            postfix: new HarmonyMethod(typeof(AutoBattle), nameof(AfterTeamEntry)));
    }

    private static void AfterTeamEntry(TeamEntry __instance, bool __result)
    {
        // A true MoveNext result is a yield: the opening roster is still being assembled.
        if (__result || __instance.isSupport || !enabled.Value) return;
        var battle = __instance.__4__this;
        if (!battle || battle != BattleController._instance) return;
        try {
            var teams = battle.teams;
            if (teams == null || teams.Count < 2) return;
            for (int i = 0; i < teams.Count; i++)
                if (teams[i]?.battleUnits == null) return;

            int playerTeam = battle.GetPlayerControlTeamID();
            if (playerTeam < 0 || playerTeam >= teams.Count) return;
            var units = teams[playerTeam].battleUnits;
            for (int i = 0; i < units.Count; i++) {
                var unit = units[i];
                if (unit && unit.heroData != null && unit.battleTeam != null && unit.IsAlive &&
                    !unit.autoFight && battle.BattleUnitControlable(unit))
                    unit.ChangeAutoType(true);
            }
        } catch (Exception ex) {
            MelonLogger.Warning($"Auto Battle gagal saat tim masuk arena: {ex}");
        }
    }
}
