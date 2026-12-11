using System;
using System.Linq;
using System.Reflection;
using Il2Cpp;
using YingtianAcademyCatalog;

int checks = 0;
void Check(bool value, string name) { if (!value) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); checks++; }
object Hook(string name, params object[] args) => typeof(Mod).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
KungfuSkillData Skill(int id, int tier, bool hide = false, bool summon = false) => new() { skillID = id, rareLv = tier, hide = hide, summonSkill = summon };
var low = Skill(1, 0); var high = Skill(2, 5); var medium = Skill(3, 3);
var selected = Catalog.Select(new[] { low, high, medium, high, Skill(4, 5, true), Skill(5, 5, false, true), Skill(-1, 5), null });
Check(Catalog.Select(new[] { Skill(0, 0) }).Count == 1, "skill zero is valid: native 吐纳法 included");
Check(selected.Select(x => x.skillID).SequenceEqual(new[] { 2, 3, 1 }), "tier descending; duplicates, hidden, summon and invalid excluded");
try { Catalog.Select(Array.Empty<KungfuSkillData>()); throw new Exception("empty accepted"); } catch (InvalidOperationException) { Check(true, "empty catalogue rejected"); }
foreach (var skill in selected) GameDataController.Instance.kungfuSkillDataBase[skill.skillID] = skill;
var inventory = new ItemListData { money = 2000, heroID = 7, forceID = 9, maxWeight = 100 };
var building = new AreaBuildingData { buildingID = 74, areaID = 67, shopItemList = inventory };
var area = new AreaData { areaID = 67 }; area.areaTiles.Add(new AreaTileData { building = building });
Check(Catalog.Owns(area, inventory), "exact Academy shop inventory selected");
Check(!Catalog.Owns(area, new ItemListData()) && !Catalog.Owns(null, inventory), "unrelated inventory and null excluded");
building.buildingID = 73; Check(!Catalog.Owns(area, inventory), "other building excluded"); building.buildingID = 74;
area.areaID = 68; Check(!Catalog.Owns(area, inventory), "other city excluded"); area.areaID = 67;
var mod = new Mod(); mod.OnInitializeMelon(); var game = new GameController();
Check(!(bool)Hook("StockPrefix", game, inventory, 1f, area), "successful catalogue replaces random generator");
Check(inventory.allItem.Select(x => x.bookData.skillID).SequenceEqual(new[] { 2, 3, 1 }), "one native book per skill, tier descending");
Check(game.Rolls == 3 && game.LastBoss == 1f && inventory.allItem.All(x => x.rareLv == 2), "native quality roll retains boss level");
Check(inventory.money == 2000 && inventory.heroID == 7 && inventory.forceID == 9 && inventory.maxWeight == 100, "money ownership and capacity preserved");
Check(inventory.itemTypeList[3].Count == 3 && inventory.weight == 3, "native item indices and weight retained");
var oldItems = inventory.allItem; var oldTypes = inventory.itemTypeList;
ItemData.FailPriceFor = 3;
Check((bool)Hook("StockPrefix", game, inventory, 1f, area) && ReferenceEquals(oldItems, inventory.allItem), "missing native price falls back without replacing stock");
ItemData.FailPriceFor = -1;
inventory.FailNextTypeAssignment = true;
Check((bool)Hook("StockPrefix", game, inventory, 1f, area) && ReferenceEquals(oldItems, inventory.allItem) && ReferenceEquals(oldTypes, inventory.itemTypeList) && inventory.weight == 3, "commit failure rolls back every modified field");
Check((bool)Hook("StockPrefix", game, new ItemListData(), 1f, area), "other shops retain vanilla generation");
inventory.allItem.RemoveAt(0); // Simulate purchase; presentation must not restore it.
Hook("ShowPrefix", new BuildingUIController { buildingData = building });
var ui = new ItemListController { targetItemList = inventory, currentDataList = inventory.allItem.AsEnumerable().Reverse().ToList() };
var prices = ui.currentDataList.ToDictionary(x => x.bookData.skillID, x => x.value);
Hook("SortPostfix", ui);
Check(ui.currentDataList.Select(x => x.itemLv).SequenceEqual(new[] { 3, 0 }), "display sorted by skill tier not book quality");
Check(inventory.allItem.Count == 2 && ui.currentDataList.All(x => x.value == prices[x.bookData.skillID]), "opening and sorting neither restocks nor reprices");
var player = new ItemListController { targetItemList = new ItemListData(), currentDataList = ui.currentDataList.AsEnumerable().Reverse().ToList() };
Hook("SortPostfix", player); Check(player.currentDataList[0].itemLv == 0, "player inventory sorting untouched");
Hook("ShowPrefix", new BuildingUIController { buildingData = new AreaBuildingData { buildingID = 10, areaID = 67 } });
ui.currentDataList.Reverse(); Hook("SortPostfix", ui); Check(ui.currentDataList[0].itemLv == 0, "display scope clears for another shop");
Console.WriteLine($"{checks} offline checks passed (managed stand-ins; NOT in-game verification).");
