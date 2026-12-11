using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

[assembly: MelonInfo(typeof(YingtianAcademyCatalog.Mod), "Yingtian Academy Catalog", "1.0.0", "Pen")]
namespace YingtianAcademyCatalog;

public sealed class Mod : MelonMod
{
    private static bool active;
    private static Mod instance;
    private static ItemListData displayedAcademy;
    private static bool displayReported;

    public override void OnInitializeMelon()
    {
        instance = this;
        try
        {
            if ((int)ItemType.Book != 3) throw new InvalidOperationException("Book enum changed.");
            Patch(typeof(GameController), nameof(GameController.GenerateShopItem),
                new[] { typeof(ItemListData), typeof(int), typeof(Il2CppSystem.Collections.Generic.List<int>),
                    typeof(float), typeof(float), typeof(AreaData), typeof(int) }, nameof(StockPrefix));
            Patch(typeof(BuildingUIController), nameof(BuildingUIController.ShowBuildingShop),
                Type.EmptyTypes, nameof(ShowPrefix));
            Patch(typeof(ItemListController), nameof(ItemListController.ResetSortType),
                Type.EmptyTypes, null, nameof(SortPostfix));
            active = true;
            LoggerInstance.Msg("READY: Academy 74 / Yingtian 67; full normal manual catalogue on native restock, highest tier first, native prices. Not a gameplay verification.");
        }
        catch
        {
            active = false;
            LoggerInstance.Error("DISABLED: required hooks unavailable; vanilla behavior retained.");
            throw;
        }
    }

    private void Patch(Type type, string name, Type[] args, string prefix = null, string postfix = null)
    {
        var method = AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
        HarmonyInstance.Patch(method,
            prefix: prefix == null ? null : new HarmonyMethod(typeof(Mod), prefix),
            postfix: postfix == null ? null : new HarmonyMethod(typeof(Mod), postfix));
    }

    private static bool StockPrefix(GameController __instance, ItemListData __0, float __4, AreaData __5)
    {
        if (!active) return true;
        bool committed = false;
        try
        {
            if (!Catalog.Owns(__5, __0)) return true;
            var database = GameDataController.Instance.kungfuSkillDataBase;
            // Copy explicitly: IL2CPP collections are not assumed to implement managed IEnumerable.
            var skills = new List<KungfuSkillData>();
            foreach (var pair in database) skills.Add(pair.Value);
            var selected = Catalog.Select(skills);
            var staged = Catalog.Stage(selected, skill =>
                new ItemData(ItemType.Book).SetBookData(skill.skillID, __instance.RandomRareLvByBossLv(__4, null)));
            Catalog.Commit(__0, staged);
            committed = true;
            instance.LoggerInstance.Msg($"STOCK: Academy catalogue={selected.Count}; highestTier={selected[0].rareLv}; lowestTier={selected[selected.Count - 1].rareLv}; native SetBookData prices; bossLv={__4}; money={__0.money}.");
            return false;
        }
        catch (Exception e)
        {
            instance.LoggerInstance.Error((committed ? "Catalogue committed; diagnostic logging failed. " :
                "Catalogue generation failed; vanilla generator continues. ") + e);
            return !committed; // Never append vanilla items after a successful commit.
        }
    }

    private static void ShowPrefix(BuildingUIController __instance)
    {
        if (!active) return;
        try
        {
            var building = __instance.buildingData;
            displayedAcademy = Catalog.IsAcademy(building) ? building.shopItemList : null;
            displayReported = false;
            // NO generation here: opening a shop never replenishes purchased books.
        }
        catch (Exception e)
        {
            displayedAcademy = null;
            instance.LoggerInstance.Warning("Academy display scope unavailable: " + e.Message);
        }
    }

    private static void SortPostfix(ItemListController __instance)
    {
        if (!active) return;
        try
        {
            if (!Catalog.Same(__instance.targetItemList, displayedAcademy)) return;
            var native = __instance.currentDataList;
            if (native == null) return;
            var sorted = new List<ItemData>();
            for (int i = 0; i < native.Count; ++i) sorted.Add(native[i]);
            sorted.Sort(Catalog.CompareBooks);
            for (int i = 0; i < sorted.Count; ++i) native[i] = sorted[i];
            if (!displayReported)
            {
                displayReported = true;
                instance.LoggerInstance.Msg($"DISPLAY: Academy visible list sorted tier descending; count={sorted.Count}. Inventory/prices unchanged.");
            }
        }
        catch (Exception e) { instance.LoggerInstance.Warning("Academy display sorting failed: " + e.Message); }
    }
}
