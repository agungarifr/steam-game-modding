using System;
using System.Collections.Generic;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace LongYinControls;

public sealed partial class ModPanel
{
    readonly CityEvents cityEvents = new();
    float nextEventRefresh;

    void AddEventSection()
    {
        var row = Box(content,"Event",0,offset,752,206);
        row.gameObject.AddComponent<Image>().color = new Color(.13f,.18f,.21f,1);
        offset += 212;
        Label(row,"Event",16,6,220,36,PanelMetrics.Section);
        var enabled = Prefs.Switch("CityEvents");
        var type = Prefs.Entry("CityEventTemplate",1);
        var city = Prefs.Entry("CityEventArea",-1);
        var cities = new List<(int Id,string Name)>();
        WorldData displayed = null;
        bool busy = false;
        void Save()
        {
            Prefs.Category.SaveToFile(false);
            nextEventRefresh = 0;
        }
        var toggle = ActionButton(row,"Aktif",625,8,110,34,() => {
            enabled.Value = !enabled.Value;
            Save();
        },out var toggleText);
        var status = Label(row,"",16,145,716,56,PanelMetrics.Status);
        Label(row,"Jenis",16,48,60,36);
        var kind = ActionButton(row,"Jenis event",80,48,230,36,() => {
            type.Value = type.Value == 3 ? 1 : 3;
            status.text = "";
            Save();
        },out var kindText);
        Label(row,"Kota",330,48,58,36);
        void Move(int direction)
        {
            if (cities.Count == 0) return;
            int index = cities.FindIndex(item => item.Id == city.Value);
            if (index < 0) index = direction > 0 ? -1 : 0;
            city.Value = cities[(index + direction + cities.Count) % cities.Count].Id;
            status.text = "";
            Save();
        }
        var prev = ActionButton(row,"‹",385,48,40,36,() => Move(-1),out _);
        var cityText = Label(row,"",430,48,258,36);
        cityText.alignment = TextAnchor.MiddleCenter;
        cityText.resizeTextMaxSize = PanelMetrics.Control;
        cityText.resizeTextMinSize = PanelMetrics.Detail;
        cityText.resizeTextForBestFit = true;
        var next = ActionButton(row,"›",695,48,40,36,() => Move(1),out _);
        var tier = Label(row,"Tier maksimum",16,98,472,36);
        var host = ActionButton(row,"Gelar sekarang",508,98,227,36,() => {
            if (busy || !enabled.Value) return;
            busy = true;
            try { status.text = cityEvents.Host(displayed,type.Value,city.Value); }
            catch (Exception ex) {
                MelonLogger.Warning($"Gelar event: {ex}");
                status.text = "Gelar gagal. Periksa peta dan log MelonLoader.";
            } finally { busy = false; }
        },out _);

        string previousState = null;
        void Report(string state, TimeData date, bool error = false)
        {
            if (state == previousState) return;
            previousState = state;
            string time = date == null ? "-" : $"{date.year}/{date.month}/{date.day}";
            string line = $"[Event {PanelShortcut.Label}] {state}; waktu={time}";
            if (error) MelonLogger.Warning(line);
            else MelonLogger.Msg(line);
        }

        void AddCity(AreaData area)
        {
            if (area == null) return;
            string name = area.GetAreaName();
            if (string.IsNullOrWhiteSpace(name)) name = $"Kota #{area.areaID}";
            cities.Add((area.areaID,name));
        }

        void Refresh()
        {
            if (Time.unscaledTime < nextEventRefresh) return;
            nextEventRefresh = Time.unscaledTime + .75f;
            toggleText.text = enabled.Value ? "Aktif" : "Mati";
            toggle.targetGraphic.color = enabled.Value ? Active : Tile;
            kind.interactable = enabled.Value;
            kindText.text = CityEvents.TypeName(type.Value);
            host.interactable = prev.interactable = next.interactable = false;
            cities.Clear();
            tier.text = "Tier maksimum   ·   menunggu dunia";
            try {
                var world = CityEvents.CurrentWorld();
                if (displayed?.Pointer != world?.Pointer) status.text = "";
                displayed = world;
                var data = GameDataController._instance;
                var save = data ? data.gameSaveData : null;
                bool loading = CityEvents.IsLoading(save);
                string state = $"GameController.worldData={world?.Pointer.ToString() ?? "-"}, " +
                    $"save.loading={save?.loading}, selesai={save?.CheckAllFinished()}, lock={GameController.mainThreadWaitForLock}";
                var date = world?.worldTime;
                if (world == null || date == null || loading) {
                    cityText.text = loading ? "Memuat dunia…" : "Menunggu dunia";
                    Report(state + ", kota belum dibaca", date);
                    return;
                }

                float maximum = GameController.GetGameMaxDifficulty();
                bool valid = maximum > 0 && float.IsFinite(maximum);
                tier.text = valid ? $"Tier maksimum   {GlobalData.GetDifficultyStarString(maximum)}   (difficulty {Show(maximum)})" :
                    "Difficulty maksimum belum tersedia";

                var ids = world.cityAreaID;
                bool useIndex = ids != null && ids.Count > 0;
                string source = useIndex ? "cityAreaID" : "Areas[areaType=0]";
                if (useIndex) {
                    for (int i = 0; i < ids.Count; i++) {
                        var area = world.GetArea(ids[i]);
                        if (area?.areaID == ids[i]) AddCity(area);
                    }
                } else {
                    var areas = world.Areas;
                    for (int i = 0; areas != null && i < areas.Count; i++) {
                        var area = areas[i];
                        if (CityEvents.IsCity(world, area)) AddCity(area);
                    }
                }
                if (city.Value == -1 && cities.Count > 0) {
                    city.Value = cities[0].Id;
                    Prefs.Category.SaveToFile(false);
                }
                int selected = cities.FindIndex(item => item.Id == city.Value);
                cityText.text = selected >= 0 ? cities[selected].Name :
                    cities.Count == 0 ? "Kota belum tersedia" : "Pilih kota";
                prev.interactable = next.interactable = enabled.Value && cities.Count > 0;
                host.interactable = enabled.Value && valid && selected >= 0 && (type.Value == 1 || type.Value == 3);
                Report($"{state}, sumber={source}, cityAreaID={ids?.Count}, Areas={world.Areas?.Count}, " +
                    $"kota={cities.Count}, difficulty={maximum}",date);
            } catch (Exception ex) {
                cities.Clear();
                cityText.text = "Data event belum siap";
                host.interactable = prev.interactable = next.interactable = false;
                Report($"Gagal membaca data event: {ex}",null,true);
            }
        }
        refresh.Add(Refresh);
    }
}
