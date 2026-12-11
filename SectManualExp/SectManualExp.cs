using LongYinPreferences;
using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(SectManualExp.ManualExpMod), "Sect Manual EXP", "1.0.0", "Manual Mods")]

namespace SectManualExp;

public sealed class ManualExpMod : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    private sealed record Comparison(HeroData Reader, KungfuSkillLvData Studied, KungfuSkillData Reference);
    private sealed record Popup(SkillExpShowPrefab View, Comparison Rate);
    private static readonly List<Popup> popups = new();
    [ThreadStatic] private static Comparison reward;
    [ThreadStatic] private static Comparison calculating;

    // Unity objects and patch state are owned by the game thread.
    private static int pendingCleanup;

    private static void FlushCleanup()
    {
        if (System.Threading.Interlocked.Exchange(ref pendingCleanup, 0) != 0)
            popups.Clear();
    }

    public override void OnUpdate() => FlushCleanup();

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("SectManualExp");
        toggle.OnEntryValueChanged.Subscribe((_, on) => { if (!on) System.Threading.Interlocked.Exchange(ref pendingCleanup, 1); });
        var hero = typeof(HeroData);
        Patch(typeof(ReadBookController), nameof(ReadBookController.GetReadExp), nameof(BeginReading), end: nameof(EndReward));
        Patch(typeof(SpeShowController), nameof(SpeShowController.ShowGetSkillExp), after: nameof(TagPopup),
            args: new[] {typeof(KungfuSkillLvData), typeof(float), typeof(int), typeof(string)});
        Patch(typeof(SkillExpShowPrefab), nameof(SkillExpShowPrefab.Update), nameof(BeginTick), end: nameof(EndReward));
        Patch(hero, nameof(HeroData.GetBookExpRate), nameof(BeginPreview), end: nameof(EndCalculation));
        Patch(hero, nameof(HeroData.AddSkillBookExp), nameof(BeginAward), end: nameof(EndCalculation));
        Patch(typeof(KungfuSkillLvData), nameof(KungfuSkillLvData.DataBase), nameof(RateDefinition));
        Patch(hero, nameof(HeroData.GetForceBookStorageExpRate), nameof(StorageRate));
        Patch(hero, nameof(HeroData.GetSkillRareLvExpRate), nameof(FinishDefinitionLookups));
    }

    private void Patch(Type type, string method, string before = null, string after = null, string end = null, Type[] args = null)
    {
        HarmonyMethod Hook(string name) => name == null ? null : new HarmonyMethod(typeof(ManualExpMod), name);
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(type, method, args), prefix: Hook(before),
            postfix: Hook(after), finalizer: Hook(end));
    }

    private static Comparison SelectReference(ReadBookController book)
    {
        var reader = GameController._instance?.worldData?.Player();
        var manual = book.targetBook?.bookData;
        if (reader == null || reader.heroID != 0 || reader.belongForceID < 0 || manual == null) return null;
        var studied = reader.FindSkill(manual.skillID);
        var source = studied?.DataBase();
        var sect = reader.GetForce(false);
        var catalog = sect?.startSkillBookID;
        if (source == null || catalog == null || source.belongForceID == sect.forceID ||
            catalog.Contains(source.skillID)) return null;

        // The sect's starting catalogue identifies its curriculum. Depositing a
        // foreign book in the library does not make that book a reference for itself.
        var database = GameDataController.Instance;
        KungfuSkillData best = null;
        (int, int, int) bestRank = (int.MaxValue, int.MaxValue, int.MaxValue);
        for (int i = 0; i < catalog.Count; i++) {
            var candidate = database.GetSkillDataBase(catalog[i]);
            if (candidate == null) continue;
            var rank = (candidate.type == source.type ? 0 : 1, Math.Abs(candidate.rareLv - source.rareLv), candidate.skillID);
            if (rank.CompareTo(bestRank) >= 0) continue;
            best = candidate;
            bestRank = rank;
        }
        return best == null ? null : new Comparison(reader, studied, best);
    }

    private static void BeginReading(ReadBookController __instance, out Comparison __state)
    {
        FlushCleanup();
        __state = reward;
        reward = Enabled ? SelectReference(__instance) : null;
    }

    private static void TagPopup(SpeShowController __instance, KungfuSkillLvData __0, float __1, int __2)
    {
        FlushCleanup();
        if (!Enabled || reward == null || __2 != 0 || __1 <= 0 || __0?.Pointer != reward.Studied.Pointer) return;
        var view = __instance.newObj?.GetComponent<SkillExpShowPrefab>();
        if (!view || view.targetSkill?.Pointer != __0.Pointer) return;
        popups.RemoveAll(p => !p.View || p.View.Pointer == view.Pointer);
        popups.Add(new Popup(view, reward));
    }

    private static void BeginTick(SkillExpShowPrefab __instance, out Comparison __state)
    {
        FlushCleanup();
        __state = reward;
        reward = null;
        if (!Enabled) return;
        for (int i = popups.Count - 1; i >= 0; i--) {
            var entry = popups[i];
            if (!entry.View) { popups.RemoveAt(i); continue; }
            if (entry.View.Pointer != __instance.Pointer) continue;
            if (__instance.totalExp <= 0 || __instance.expType != 0 || __instance.targetSkill?.Pointer != entry.Rate.Studied.Pointer)
                popups.RemoveAt(i);
            else reward = entry.Rate;
            break;
        }
    }

    private static void EndReward(Comparison __state) => reward = __state;

    private static void BeginPreview(HeroData __instance, KungfuSkillLvData __0, out Comparison __state) =>
        BeginCalculation(__instance, __0, out __state);

    private static void BeginAward(HeroData __instance, KungfuSkillLvData __1, out Comparison __state) =>
        BeginCalculation(__instance, __1, out __state);

    private static void BeginCalculation(HeroData hero, KungfuSkillLvData skill, out Comparison state)
    {
        state = calculating;
        calculating = Enabled && reward != null && hero.Pointer == reward.Reader.Pointer && skill?.Pointer == reward.Studied.Pointer
            ? reward : null;
    }

    // Both native formulas read Type, attribute requirements and rarity from
    // DataBase(). Only answer those lookups with the reference definition.
    private static bool RateDefinition(KungfuSkillLvData __instance, ref KungfuSkillData __result)
    {
        if (!Enabled || calculating == null || __instance.Pointer != calculating.Studied.Pointer) return true;
        __result = calculating.Reference;
        return false;
    }

    private static void StorageRate(HeroData __instance, ref int __0)
    {
        if (Enabled && calculating != null && __instance.Pointer == calculating.Reader.Pointer && __0 == calculating.Studied.skillID)
            __0 = calculating.Reference.skillID;
    }

    private static void FinishDefinitionLookups(HeroData __instance)
    {
        // GetSkillRareLvExpRate already received the reference rarity. Everything
        // after this point (name, XP limits, overflow, upgrades) uses the studied skill.
        if (Enabled && calculating != null && __instance.Pointer == calculating.Reader.Pointer) calculating = null;
    }

    private static void EndCalculation(Comparison __state) => calculating = __state;
}
