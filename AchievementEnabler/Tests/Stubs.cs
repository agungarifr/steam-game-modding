// Test doubles only: these files are excluded from the shipped mod.
using System;
using System.Reflection;
namespace Il2Cpp {
 public class WorldData { public bool cheated; }
 public class GameController { public static GameController Instance; public WorldData worldData; }
 public class GameDataController { public void ChangeAchStats(int id, float delta) {} }
}
namespace HarmonyLib {
 public class Harmony { public void Patch(MethodInfo m, HarmonyMethod prefix, HarmonyMethod finalizer) {} }
 public class HarmonyMethod { public HarmonyMethod(Type t, string name) {} }
 public static class AccessTools { public static MethodInfo DeclaredMethod(Type t, string n, Type[] a) => t.GetMethod(n,a); }
}
namespace MelonLoader {
 public class MelonInfoAttribute : Attribute { public MelonInfoAttribute(Type t,string n,string v,string a) {} }
 public class Logger { public void Msg(string s) {} }
 public class MelonMod { public Logger LoggerInstance = new(); public HarmonyLib.Harmony HarmonyInstance = new(); public virtual void OnInitializeMelon() {} }
 public class MelonPreferences_Entry<T> { public T Value; }
 public class Category { public MelonPreferences_Entry<T> CreateEntry<T>(string n,T v,string description) => new() { Value=v }; }
 public static class MelonPreferences { public static Category CreateCategory(string n) => new(); }
 public static class MelonLogger { public static void Msg(string s) {} }
}
