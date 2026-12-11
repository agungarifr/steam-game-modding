// Managed stand-ins ONLY. These tests do not pretend to execute Unity/IL2CPP/Harmony.
using System;
using System.Reflection;
namespace MelonLoader
{
    [AttributeUsage(AttributeTargets.Assembly)] public sealed class MelonInfoAttribute : Attribute
    { public MelonInfoAttribute(Type t, string n, string v, string a) {} }
    public class Logger { public void Msg(string s) {} public void Warning(string s) {} public void Error(string s) {} }
    public class MelonMod
    { public Logger LoggerInstance = new(); public HarmonyLib.Harmony HarmonyInstance = new(); public virtual void OnInitializeMelon() {} }
}
namespace HarmonyLib
{
    public class Harmony { public void Patch(MethodInfo m, HarmonyMethod prefix = null, HarmonyMethod postfix = null) {} }
    public class HarmonyMethod { public HarmonyMethod(Type t, string n) {} }
    public static class AccessTools { public static MethodInfo DeclaredMethod(Type t, string n, Type[] a) => t.GetMethod(n, a); }
}
namespace Il2CppSystem.Collections.Generic { public class List<T> : System.Collections.Generic.List<T> {} }
namespace Il2Cpp
{
    public enum ItemType { Book = 3 }
    public class KungfuSkillData
    { public bool hide, summonSkill; public int skillID, rareLv, type; public string name = "Skill"; }
    public class BookData { public int skillID; }
    public class ItemData
    {
        public ItemType type; public int itemLv, rareLv, value, subType; public float weight = 1; public BookData bookData;
        public static int FailPriceFor = -1;
        public ItemData(ItemType t) { type = t; }
        public ItemData SetBookData(int id, int quality)
        {
            var skill = GameDataController.Instance.kungfuSkillDataBase[id];
            bookData = new BookData { skillID = id }; itemLv = skill.rareLv; rareLv = quality; subType = skill.type;
            value = id == FailPriceFor ? 0 : (int)Math.Round(500 * Math.Pow(2, itemLv) * (1 + .2 * quality)); return this;
        }
    }
    public class ItemListData
    {
        private static long next; public IntPtr Pointer = new(++next);
        public int money, heroID, forceID; public float weight, maxWeight;
        public System.Collections.Generic.List<ItemData> allItem = new();
        private System.Collections.Generic.List<System.Collections.Generic.List<ItemData>> types = new();
        public bool FailNextTypeAssignment;
        public System.Collections.Generic.List<System.Collections.Generic.List<ItemData>> itemTypeList
        { get => types; set { if (FailNextTypeAssignment) { FailNextTypeAssignment = false; throw new Exception("injected commit failure"); } types = value; } }
        public void GetItem(ItemData item, bool pop = false)
        { allItem.Add(item); while (types.Count <= (int)item.type) types.Add(new()); types[(int)item.type].Add(item); weight += item.weight; }
    }
    public class AreaBuildingData { public int buildingID, areaID; public ItemListData shopItemList; }
    public class AreaTileData { public AreaBuildingData building; }
    public class AreaData { public int areaID; public System.Collections.Generic.List<AreaTileData> areaTiles = new(); }
    public class GameDataController
    { public static GameDataController Instance = new(); public System.Collections.Generic.Dictionary<int, KungfuSkillData> kungfuSkillDataBase = new(); }
    public class GameController
    {
        public int Rolls; public float LastBoss;
        public int RandomRareLvByBossLv(float boss, object random = null) { Rolls++; LastBoss = boss; return 2; }
        public void GenerateShopItem(ItemListData list, int n, Il2CppSystem.Collections.Generic.List<int> types, float lv, float boss, AreaData area, int sub) {}
    }
    public class BuildingUIController { public AreaBuildingData buildingData; public void ShowBuildingShop() {} }
    public class ItemListController
    { public ItemListData targetItemList; public System.Collections.Generic.List<ItemData> currentDataList = new(); public void ResetSortType() {} }
}
