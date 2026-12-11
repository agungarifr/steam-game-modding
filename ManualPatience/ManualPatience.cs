using LongYinPreferences;
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(ManualPatience.FullPatience), "Manual Patience", "1.1.0", "Manual Patience")]

namespace ManualPatience;

public sealed class FullPatience : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    private static readonly Dictionary<IntPtr, Action> tiles = new();
    private static ReadBookController reader;
    private static float originalScore, lastScore;

    // Retain the score the game earned between our writes. The confirmed payout
    // belongs to the game once the reading session has ended.
    private static void ReleaseOverrides()
    {
        if (reader && reader.reading)
            reader.totalExp = originalScore + (reader.totalExp - lastScore);
        reader = null;
        foreach (var restore in tiles.Values) restore();
        tiles.Clear();
    }

    // Unity objects and patch state are owned by the game thread.
    private static int pendingCleanup;

    private static void FlushCleanup()
    {
        if (System.Threading.Interlocked.Exchange(ref pendingCleanup, 0) != 0)
            ReleaseOverrides();
    }

    public override void OnUpdate() => FlushCleanup();

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("ManualPatience");
        toggle.OnEntryValueChanged.Subscribe((_, on) => { if (!on) System.Threading.Interlocked.Exchange(ref pendingCleanup, 1); });
        var tile = typeof(ReadBookTextController);
        var prefix = new HarmonyMethod(typeof(FullPatience), nameof(RemovePatienceLoss));
        // Init prepares the tile UI. OnClick charges its cost, while ReadText
        // also handles tiles read indirectly by a row or column effect.
        foreach (string method in new[] {
            nameof(ReadBookTextController.Init),
            nameof(ReadBookTextController.OnClick),
            nameof(ReadBookTextController.ReadText)
        }) {
            MethodInfo target = AccessTools.DeclaredMethod(tile, method);
            HarmonyInstance.Patch(target, prefix: prefix);
        }

        // Both the confirmation and the actual reading job call this getter.
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(BookData), nameof(BookData.ReadDayCost)),
            prefix: new HarmonyMethod(typeof(FullPatience), nameof(ReadingDays)));

        var reader = typeof(ReadBookController);
        var setScore = new HarmonyMethod(typeof(FullPatience), nameof(SetReadingScore));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(reader, nameof(ReadBookController.ShowReadBookPanel)), prefix: new HarmonyMethod(typeof(FullPatience), nameof(BeginPanel)), postfix: setScore);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(reader, nameof(ReadBookController.Update)), prefix: setScore);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(reader, nameof(ReadBookController.SureFinishRead)), prefix: setScore);
    }

    private static bool ReadingDays(ref int __result)
    {
        if (!Enabled) return true;
        __result = (int)Prefs.ReadDays.Value;
        return false;
    }

    private static void BeginPanel()
    {
        FlushCleanup();
        if (!Enabled) return;
        reader = null;
        ReleaseOverrides();
    }

    private static void SetReadingScore(ReadBookController __instance)
    {
        // After confirmation the game owns the pending payout and resets it once collected.
        FlushCleanup();
        if (!Enabled || !__instance.reading) return;
        if (reader != __instance) originalScore = __instance.totalExp;
        else originalScore += __instance.totalExp - lastScore;
        reader = __instance;
        lastScore = Prefs.Reading.Value;
        __instance.totalExp = lastScore;
    }

    private static void RemovePatienceLoss(ReadBookTextController __instance)
    {
        FlushCleanup();
        if (!Enabled) return;
        var tile = __instance.textData;
        if (tile == null || (tile.costPatient <= 0 && tile.patient >= 0)) return;
        if (!tiles.ContainsKey(tile.Pointer)) {
            var cost = tile.costPatient;
            var effect = tile.patient;
            tiles.Add(tile.Pointer, () => {
                if (cost > 0 && tile.costPatient == 0) tile.costPatient = cost;
                if (effect < 0 && tile.patient == 0) tile.patient = effect;
            });
        }

        // The game subtracts costPatient and separately adds the signed patient effect.
        if (tile.costPatient > 0) tile.costPatient = 0;
        if (tile.patient < 0) tile.patient = 0;
    }
}
