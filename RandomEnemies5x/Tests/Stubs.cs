// Test doubles, excluded from the installed mod. No native/Steam validation here.
using System;
using System.Collections.Generic;
using System.Reflection;
namespace Il2Cpp {
 public enum CustomDifficultyType { expRate, fameRate, maxweightRate, selfforceExpRate, otherforceExpRate, randomEnemyStrength, randomEnemyNum, badfameRate, maxSkillNum, teammateLimit, aiForceDevelopSpeed }
 public class CustomDifficultyData {
  readonly Dictionary<int,int> levels = new();
  public int GetDifficultyLv(CustomDifficultyType t) => GetDifficultyLv((int)t);
  public int GetDifficultyLv(int t) => levels.TryGetValue(t,out var v) ? v : 0;
  public void SetDifficultyLv(CustomDifficultyType t,int v) => levels[(int)t]=v;
  public float GetDifficultyRate(CustomDifficultyType t) => GetDifficultyLv(t)*0.2f;
  public string GetDescribe(int t) => "vanilla";
 }
 public class HeroData {}
 public class KungfuSkillLvData {}
 public enum SexLimit { None }
 public class GameController {
  public void GenerateRandomEnemy(int n) {}
  public HeroData GenerateHeroData(string n,int id,int f,float l,HeroData h,bool temp,SexLimit sex,bool random,bool outside) => new();
  public void UpgradeSkill(HeroData h,KungfuSkillLvData s,int l,bool show,bool max,bool force) {}
 }
 public class PlotController { public int GetRandomEnemyNum(float a,float b,float c,float d,float e) => 0; }
}
namespace HarmonyLib {
 public class Harmony { public void Patch(MethodInfo m,HarmonyMethod prefix=null,HarmonyMethod postfix=null,HarmonyMethod finalizer=null) {} }
 public class HarmonyMethod { public HarmonyMethod(Type t,string n) {} }
 public static class AccessTools { public static MethodInfo DeclaredMethod(Type t,string n,Type[] a) => t.GetMethod(n,a); }
}
namespace MelonLoader {
 public class MelonInfoAttribute : Attribute { public MelonInfoAttribute(Type t,string n,string v,string a) {} }
 public class Logger { public void Msg(string s) {} public void Error(string s) {} public void Warning(string s) {} }
 public class MelonMod { public Logger LoggerInstance = new(); public HarmonyLib.Harmony HarmonyInstance = new(); public virtual void OnInitializeMelon() {} }
 public static class MelonLogger { public static List<string> Messages = new(); public static void Msg(string s) => Messages.Add(s); }
}
