using System;
using Il2Cpp;
using MelonLoader;
using CityIds = Il2CppSystem.Collections.Generic.List<int>;
using Events = Il2CppSystem.Collections.Generic.List<Il2Cpp.EventData>;

namespace LongYinControls;

internal sealed class CityEvents
{
    WorldData uncertainWorld;

    internal static WorldData CurrentWorld()
    {
        var game = GameController.Instance;
        return game ? game.worldData : null;
    }

    internal static bool IsLoading(GameSaveData save) =>
        save?.loading == true && !save.CheckAllFinished();

    // In this build areaType 0 matches the cityAreaID set in the saved area records.
    internal static bool IsCity(WorldData world, AreaData area)
    {
        if (area == null) return false;
        var ids = world.cityAreaID;
        return ids != null && ids.Count > 0 ? ids.Contains(area.areaID) : area.areaType == 0;
    }

    internal static string TypeName(int type) => type == 3 ? "Lelang" : "Turnamen Bela Diri";

    internal static bool SupportedTemplate(WorldEventDataBase template, int type)
    {
        bool auction = type == 3;
        return (type == 1 || auction) && template != null && template.id == type &&
            template.name == (auction ? "拍卖大会" : "比武大赛") &&
            template.eventData?.eventOutTimeCallFuc == (auction ? "AuctionOutTime" : "FightMatchOutTime") &&
            template.eventData.difficultyRate == 1 && template.eventRandomArea == WorldEventRandomArea.RandomCity &&
            template.lastTime > 0 && template.lastTime < template.repeatDay && template.startTime != null &&
            (int)template.repeatType == 0 && template.repeatDayRandomRange == 0 &&
            string.IsNullOrEmpty(template.startCallPlot) && !(template.plotSignRequirements?.Count > 0) &&
            !template.noRandomDifficulty && template.forceDifficulty == -1;
    }

    static bool Conflicts(Events events, string callback, int city, bool anyCity)
    {
        for (int i = 0; i < events.Count; i++) {
            var item = events[i];
            if (item?.eventOutTimeCallFuc == callback &&
                (anyCity || item.areaID == null || item.areaID.Count == 0 || item.areaID.Contains(city)))
                return true;
        }
        return false;
    }

    static int Copies(Events events, EventData created)
    {
        int count = 0;
        for (int i = 0; i < events.Count; i++)
            if (events[i]?.Pointer == created.Pointer) count++;
        return count;
    }

    internal string Host(WorldData displayed, int type, int city)
    {
        var world = CurrentWorld();
        if (world == null || displayed?.Pointer != world.Pointer)
            return "Dunia atau kota berubah. Pilih kembali kota tujuan.";
        var data = GameDataController._instance;
        if (!data || IsLoading(data.gameSaveData) || GameController.mainThreadWaitForLock)
            return "Tunggu sampai pemuatan dunia selesai.";
        var area = world.GetArea(city);
        if (area?.areaID != city || !IsCity(world, area))
            return "Kota tujuan sudah berubah. Pilih kembali kota.";
        if (uncertainWorld?.Pointer == world.Pointer)
            return "Registrasi sebelumnya belum pasti. Periksa peta dan muat ulang save.";
        var factory = WorldEventController._instance;
        var source = RandomEventController._instance;
        var info = InfoController._instance;
        var plot = PlotController._instance;
        var fight = FightMatchController._instance;
        var auction = AuctionController._instance;
        if (!factory || !source || !info || !info.inited || !plot || !fight || !auction ||
            world.WorldEventDatas == null || world.AreaMapRandomEventDatas == null)
            return "Controller event atau daftar dunia belum siap.";
        if (plot.plotHappen || fight.fightMatchPanel && fight.fightMatchPanel.activeInHierarchy ||
            auction.auctionPanel && auction.auctionPanel.activeInHierarchy)
            return "Selesaikan dialog, turnamen, atau lelang yang sedang berlangsung.";

        var template = source.GetWorldEventDataBase(type);
        bool isAuction = type == 3;
        string callback = isAuction ? "AuctionOutTime" : "FightMatchOutTime";
        if (!SupportedTemplate(template, type))
            return "Definisi atau jadwal event berbeda dari template yang didukung.";
        if (world.worldTime == null) return "Tanggal dunia belum tersedia.";
        long elapsed = world.worldTime.DeltaDay(template.startTime);
        long until = elapsed < 0 ? -elapsed : (template.repeatDay - elapsed % template.repeatDay) % template.repeatDay;
        bool replace = until > 0 && until <= template.lastTime;
        bool anyCity = isAuction || replace || until == 0;
        if (Conflicts(world.WorldEventDatas, callback, city, anyCity) ||
            Conflicts(world.AreaMapRandomEventDatas, callback, city, anyCity))
            return $"{TypeName(type)} sudah aktif di {(anyCity ? "dunia" : "kota")} ini. Tunggu sampai selesai.";
        if (until == 0) return "Jadwal bawaan jatuh hari ini. Hanya jadwal mendatang yang dapat ditimpa.";

        string key = null, marker = null;
        var log = world.PlotEventLog;
        if (replace) {
            if (!EventCalendar.Installed || log?.plotEventLogData == null ||
                !EventCalendar.UniqueTemplate(factory, template))
                return "Penimpaan batal: scheduler, template unik, atau penyimpanan dunia belum siap.";
            key = EventCalendar.Key(type);
            string stamp = EventCalendar.Stamp(template, elapsed + until);
            if (log.HaveKey(key) && log.Get(key)?.StartsWith(stamp, StringComparison.Ordinal) == true)
                return "Jadwal bawaan ini sudah ditimpa oleh gelaran sebelumnya.";
            marker = stamp + city.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var tiles = area?.areaTiles;
        var roads = area?.roadTiles;
        if (tiles == null || roads == null || roads.Count == 0)
            return "Kota belum memiliki tile jalan yang siap.";
        for (int i = 0; i < roads.Count; i++) {
            int index = roads[i];
            if (index < 0 || index >= tiles.Count || tiles[index] == null)
                return "Data tile jalan kota tidak valid.";
        }

        float maximum = GameController.GetGameMaxDifficulty();
        if (!float.IsFinite(maximum) || maximum <= 0) return "Difficulty maksimum tidak valid.";
        var targets = new CityIds();
        targets.Add(city);
        var preview = template.eventData.Clone().Cast<EventData>();
        preview.areaID = targets;
        preview.areaMapTileID = new CityIds();
        preview.areaMapTileID.Add(roads[0]);
        preview.isAreaEvent = true;
        preview.difficulty = maximum;
        int tier = preview.GetEventRareLv();
        if (tier < 0 || string.IsNullOrWhiteSpace(preview.Name()) || string.IsNullOrWhiteSpace(preview.GetDescribe(true)))
            return "Tier maksimum tidak dapat ditampilkan oleh game.";

        string location = area.GetAreaName();
        int beforeWorld = world.WorldEventDatas.Count, beforeMap = world.AreaMapRandomEventDatas.Count;
        // Keep the lock if placement or registration fails halfway through the native call.
        uncertainWorld = world;
        try {
            var created = factory.CreateWorldEvent(template.eventData, targets, template.lastTime, maximum, -1, false);
            if (created != null && Copies(world.WorldEventDatas, created) == 1 &&
                Copies(world.AreaMapRandomEventDatas, created) == 1 && created.isAreaEvent &&
                created.areaID?.Count == 1 && created.areaID[0] == city && created.areaMapTileID?.Count == 1 &&
                roads.Contains(created.areaMapTileID[0]) && created.difficulty == maximum &&
                created.eventOutTimeCallFuc == callback && created.leftTime > 0) {
                string result = $"{TypeName(type)} digelar di {location}. Tier {tier}, tersisa {created.leftTime} hari.";
                if (replace) {
                    try {
                        log.Set(key, marker);
                        if (log.Get(key) != marker) throw new InvalidOperationException("Penanda gagal diverifikasi.");
                    } catch (Exception ex) {
                        MelonLogger.Warning($"Gagal mencatat penggantian jadwal: {ex}");
                        return result + " Penimpaan jadwal belum pasti. Muat save sebelum gelaran.";
                    }
                    result += $" Jadwal bawaan {until} hari lagi ditimpa.";
                }
                uncertainWorld = null;
                return result;
            }
        } catch (Exception ex) {
            MelonLogger.Warning($"Pembuatan event {type} di kota {city}: {ex}");
        }
        return $"Registrasi belum pasti (dunia {beforeWorld}→{world.WorldEventDatas.Count}, " +
            $"peta {beforeMap}→{world.AreaMapRandomEventDatas.Count}). Periksa peta dan muat ulang save.";
    }
}
