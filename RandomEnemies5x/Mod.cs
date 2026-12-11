using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(RandomEnemies5x.Mod), "Random Enemies 5x", "1.0.0", "Pen")]
namespace RandomEnemies5x;

public sealed class Mod : MelonMod
{
    private static bool active;
    [ThreadStatic] private static Trace current;
    private static readonly Dictionary<string, int> reports = new();

    public override void OnInitializeMelon()
    {
        if ((int)CustomDifficultyType.randomEnemyStrength != 5 ||
            (int)CustomDifficultyType.randomEnemyNum != 6)
            throw new InvalidOperationException("Difficulty enum changed; refusing to patch.");
        try
        {
            Patch(typeof(CustomDifficultyData), nameof(CustomDifficultyData.GetDifficultyRate),
                new[] { typeof(CustomDifficultyType) }, nameof(RatePrefix));
            Patch(typeof(CustomDifficultyData), nameof(CustomDifficultyData.GetDescribe),
                new[] { typeof(int) }, null, nameof(DescribePostfix));
            active = true;
            // A temporary object, NOT the player's save or menu settings.
            var probe = new CustomDifficultyData();
            foreach (var type in new[] { CustomDifficultyType.randomEnemyStrength, CustomDifficultyType.randomEnemyNum })
            {
                probe.SetDifficultyLv(type, 5);
                if (probe.GetDifficultyRate(type) != Scaling.AdditiveRate)
                    throw new InvalidOperationException("Native rate self-test failed: " + type);
                probe.SetDifficultyLv(type, 0);
                if (probe.GetDifficultyRate(type) != 0f)
                    throw new InvalidOperationException("Neutral setting changed: " + type);
            }
            LoggerInstance.Msg("READY: max sliders = +400% / 5x. Native getter self-test passed; gameplay consumption is logged separately.");
        }
        catch
        {
            active = false; // Installed prefixes/postfixes become no-ops.
            LoggerInstance.Error("DISABLED: patch initialization/self-test failed.");
            throw;
        }
        // Read-only evidence hooks. Their failure must not disable the multiplier.
        TryTrace(typeof(GameController), nameof(GameController.GenerateRandomEnemy), new[] { typeof(int) });
        TryTrace(typeof(PlotController), nameof(PlotController.GetRandomEnemyNum),
            new[] { typeof(float), typeof(float), typeof(float), typeof(float), typeof(float) }, nameof(CountPostfix));
        TryTrace(typeof(GameController), nameof(GameController.GenerateHeroData),
            new[] { typeof(string), typeof(int), typeof(int), typeof(float), typeof(HeroData), typeof(bool), typeof(SexLimit), typeof(bool), typeof(bool) });
        TryTrace(typeof(GameController), nameof(GameController.UpgradeSkill),
            new[] { typeof(HeroData), typeof(KungfuSkillLvData), typeof(int), typeof(bool), typeof(bool), typeof(bool) });
    }

    private void Patch(Type type, string name, Type[] args, string prefix = null, string postfix = null, string finalizer = null)
    {
        var method = AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
        HarmonyInstance.Patch(method,
            prefix: prefix == null ? null : new HarmonyMethod(typeof(Mod), prefix),
            postfix: postfix == null ? null : new HarmonyMethod(typeof(Mod), postfix),
            finalizer: finalizer == null ? null : new HarmonyMethod(typeof(Mod), finalizer));
    }

    private void TryTrace(Type type, string name, Type[] args, string postfix = null)
    {
        try { Patch(type, name, args, nameof(BeginTrace), postfix, nameof(EndTrace)); }
        catch (Exception e) { LoggerInstance.Warning("Diagnostic hook unavailable: " + name + " / " + e.Message); }
    }

    private static bool RatePrefix(CustomDifficultyData __instance, CustomDifficultyType __0, ref float __result)
    {
        if (!active || __instance == null || ((int)__0 != 5 && (int)__0 != 6)) return true;
        if (!Scaling.Applies((int)__0, __instance.GetDifficultyLv(__0))) return true;
        __result = Scaling.AdditiveRate;
        // Only these counters inside a gameplay scope prove a native consumer ran.
        for (var trace = current; trace != null; trace = trace.Parent)
        {
            if ((int)__0 == 5) trace.StrengthReads++;
            else trace.NumberReads++;
        }
        return false;
    }

    private static void DescribePostfix(CustomDifficultyData __instance, int __0, ref string __result)
    {
        if (!active || __instance == null || (__0 != 5 && __0 != 6)) return;
        if (!Scaling.Applies(__0, __instance.GetDifficultyLv(__0))) return;
        // Explicit text prevents a stale vanilla +100% label. Gameplay uses RatePrefix.
        var label = __0 == 5 ? "Random enemy strength" : "Number of random enemies";
        __result = label + " <color=#C94B43>+400% (5x)</color>";
    }

    private sealed class Trace
    {
        internal Trace Parent;
        internal string Name;
        internal int StrengthReads, NumberReads;
        internal int? Result;
    }

    private static void BeginTrace(MethodBase __originalMethod, out Trace __state)
    {
        __state = new Trace { Parent = current, Name = __originalMethod.Name };
        current = __state;
    }

    private static void CountPostfix(int __result)
    {
        if (current != null) current.Result = __result;
    }

    private static Exception EndTrace(Exception __exception, Trace __state)
    {
        if (__state == null) return __exception;
        current = __state.Parent;
        try
        {
            if (__state.StrengthReads + __state.NumberReads == 0) return __exception;
            reports.TryGetValue(__state.Name, out var n);
            if (n >= 12) return __exception;
            reports[__state.Name] = n + 1;
            MelonLogger.Msg($"[Random Enemies 5x] GAMEPLAY {__state.Name}: strength5xReads={__state.StrengthReads}, number5xReads={__state.NumberReads}" +
                (__state.Result.HasValue ? $", finalEnemyCount={__state.Result.Value}" : "") +
                (__exception == null ? "; completed" : "; original threw " + __exception.GetType().Name));
        }
        catch { /* Diagnostics must never replace the original game's exception. */ }
        return __exception;
    }
}
