using System;
using AchievementEnabler;
using Il2Cpp;
using MelonLoader;

static class Tests
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS: "+name); count++; }
    static void Main()
    {
        Mod.Enabled = new MelonPreferences_Entry<bool> { Value = true };
        GameController.Instance = null;
        Mod.BeforeProgress(out var s); Check(s == null, "no controller untouched");
        GameController.Instance = new();
        Mod.BeforeProgress(out s); Check(s == null, "no world untouched");
        var world = new WorldData(); GameController.Instance.worldData = world;
        Mod.BeforeProgress(out s); Check(s == null && !world.cheated, "clean world untouched");
        world.cheated = true; Mod.Enabled.Value = false;
        Mod.BeforeProgress(out s); Check(s == null && world.cheated, "disabled preserves flag");
        Mod.Enabled.Value = true; Mod.BeforeProgress(out s);
        Check(s != null && !world.cheated, "flag bypass during original call");
        Mod.BeforeProgress(out var nested); Mod.AfterProgress(null,nested);
        Check(nested == null && !world.cheated, "nested calls preserve outer scope");
        Check(Mod.AfterProgress(null,s) == null && world.cheated, "success restores original flag");
        Mod.BeforeProgress(out s); var error = new Exception("original failure");
        Check(ReferenceEquals(Mod.AfterProgress(error,s),error) && world.cheated, "exception restored and propagated");
        Mod.BeforeProgress(out s); var other = new WorldData(); GameController.Instance.worldData = other;
        Mod.AfterProgress(null,s); Check(world.cheated && !other.cheated, "restore captured world not replacement");
        new Mod().OnInitializeMelon(); Check(Mod.Enabled.Value, "enabled by default");
        Console.WriteLine($"{count}/{count} managed logic tests passed. Native Harmony/Steam integration NOT tested.");
    }
}
