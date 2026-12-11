using System;
using System.Collections.Generic;
using Il2Cpp;

namespace YingtianAcademyCatalog;

internal static class Catalog
{
    internal const int AreaId = 67, BuildingId = 74;

    internal static bool IsAcademy(AreaBuildingData building) =>
        building != null && building.buildingID == BuildingId && building.areaID == AreaId;

    internal static bool Same(ItemListData a, ItemListData b) =>
        a != null && b != null && a.Pointer == b.Pointer;

    internal static bool Owns(AreaData area, ItemListData inventory)
    {
        if (area == null || area.areaID != AreaId || inventory == null || area.areaTiles == null) return false;
        foreach (var tile in area.areaTiles)
            if (tile != null && IsAcademy(tile.building) && Same(tile.building.shopItemList, inventory)) return true;
        return false;
    }

    internal static List<KungfuSkillData> Select(IEnumerable<KungfuSkillData> skills)
    {
        var result = new List<KungfuSkillData>();
        var ids = new HashSet<int>();
        foreach (var skill in skills)
            if (skill != null && !skill.hide && !skill.summonSkill && skill.skillID >= 0 &&
                skill.rareLv >= 0 && !string.IsNullOrWhiteSpace(skill.name) && ids.Add(skill.skillID)) result.Add(skill);
        result.Sort((a, b) =>
        {
            int order = b.rareLv.CompareTo(a.rareLv);
            if (order == 0) order = a.type.CompareTo(b.type);
            return order == 0 ? a.skillID.CompareTo(b.skillID) : order;
        });
        if (result.Count == 0) throw new InvalidOperationException("No eligible skills; keeping vanilla stock.");
        return result;
    }

    // Build completely off to the side. Missing prices NEVER get invented.
    internal static ItemListData Stage(List<KungfuSkillData> skills, Func<KungfuSkillData, ItemData> makeBook)
    {
        var staged = new ItemListData();
        foreach (var skill in skills)
        {
            var book = makeBook(skill);
            if (book == null || book.type != ItemType.Book || book.bookData == null ||
                book.bookData.skillID != skill.skillID || book.itemLv != skill.rareLv || book.value <= 0 ||
                !float.IsFinite(book.weight) || book.weight < 0)
                throw new InvalidOperationException("Invalid native book/price for skill " + skill.skillID + "; keeping vanilla stock.");
            staged.GetItem(book, false);
        }
        if (staged.allItem.Count != skills.Count || !float.IsFinite(staged.weight))
            throw new InvalidOperationException("Catalogue count/weight mismatch; keeping vanilla stock.");
        return staged;
    }

    internal static void Commit(ItemListData target, ItemListData staged)
    {
        var oldItems = target.allItem;
        var oldTypes = target.itemTypeList;
        float oldWeight = target.weight;
        try
        {
            target.allItem = staged.allItem;
            target.itemTypeList = staged.itemTypeList;
            target.weight = staged.weight;
        }
        catch
        {
            target.allItem = oldItems;
            target.itemTypeList = oldTypes;
            target.weight = oldWeight;
            throw;
        }
        // money, heroID, forceID and maxWeight stay native.
    }

    internal static int CompareBooks(ItemData a, ItemData b)
    {
        if (a == null) return b == null ? 0 : 1;
        if (b == null) return -1;
        int order = b.itemLv.CompareTo(a.itemLv);
        if (order == 0) order = a.subType.CompareTo(b.subType);
        if (order == 0) order = (a.bookData?.skillID ?? int.MaxValue).CompareTo(b.bookData?.skillID ?? int.MaxValue);
        return order == 0 ? b.rareLv.CompareTo(a.rareLv) : order;
    }
}
