using System.Collections.Generic;
using LongYinPreferences;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(LongYinMods.MapWeatherVisuals), "Map Weather Visuals Off", "1.3.0", "Long Yin Mods")]

namespace LongYinMods;

public sealed class MapWeatherVisuals : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    private static GameObject processedMap;
    private static WeatherController hiddenController;
    private static GameObject hideToken;

    private static readonly HashSet<GameObject> hidden = new();
    private static readonly HashSet<ParticleSystemRenderer> suppressed = new();
    private static float exposure;
    private static bool changedExposure;

    private static void Hide(GameObject obj)
    {
        if (!obj || !obj.activeSelf) return;
        hidden.Add(obj);
        obj.SetActive(false);
    }

    private static void RestoreMap()
    {
        ReleaseWeather();
        foreach (var obj in hidden) if (obj) obj.SetActive(true);
        foreach (var renderer in suppressed) if (renderer) renderer.forceRenderingOff = false;
        hidden.Clear();
        suppressed.Clear();
        processedMap = null;
    }

    // Unity objects and patch state are owned by the game thread.
    private static int pendingCleanup;

    private static void FlushCleanup()
    {
        if (System.Threading.Interlocked.Exchange(ref pendingCleanup, 0) != 0)
            RestoreMap();
    }

    public override void OnUpdate() => FlushCleanup();

    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("MapWeatherVisuals");
        toggle.OnEntryValueChanged.Subscribe((_, on) => { if (!on) System.Threading.Interlocked.Exchange(ref pendingCleanup, 1); });
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(WeatherController), nameof(WeatherController.Update)),
            postfix: new HarmonyMethod(typeof(MapWeatherVisuals), nameof(AfterWeatherUpdate)));
        HarmonyInstance.Patch(AccessTools.DeclaredMethod(typeof(SkyController), nameof(SkyController.GenerateCloud)),
            postfix: new HarmonyMethod(typeof(MapWeatherVisuals), nameof(HideMapCloudLayer)));
    }

    private static void HideMapCloudLayer(SkyObjType __0, GameObject __result)
    {
        FlushCleanup();
        if (!Enabled || __0 != SkyObjType.BigMap || !__result) return;
        var parent = __result.transform.parent;
        // The native sky controller has separate Cloud and Bird containers.
        if (parent && parent.name == "Cloud" && parent.gameObject.activeSelf)
            Hide(parent.gameObject);
    }

    private static void AfterWeatherUpdate(WeatherController __instance)
    {
        FlushCleanup();
        if (!Enabled) return;
        var objects = GameObjectController._instance;
        var map = objects ? objects.bigMap : null;
        var mapUI = objects ? objects.bigMapUIPanel : null;
        bool onMap = (map && map.activeInHierarchy) || (mapUI && mapUI.activeInHierarchy);
        var root = __instance.weatherSpeObjRoot;

        if (hiddenController && (!onMap || hiddenController != __instance))
            ReleaseWeather();

        if (onMap && root && __instance.needHideWeatherObj != null)
        {
            if (!hideToken)
            {
                hideToken = new GameObject("MapWeatherVisuals.Visibility");
                hideToken.transform.SetParent(__instance.transform, false);
            }
            if (hiddenController != __instance)
            {
                __instance.SetWeatherSpeActive(false, hideToken);
                hiddenController = __instance;
                MelonLogger.Msg($"Weather hidden on global map: {root.name}, {root.transform.childCount} effect groups.");
            }
            // Some transitions directly reactivate the object outside the visibility API.
            if (root.activeSelf) root.SetActive(false);
            if (__instance.currentExposure != 0f) {
                exposure = __instance.currentExposure;
                changedExposure = true;
                __instance.SetExposure(0f);
            }
        }

        if (map && map != processedMap && map.activeInHierarchy)
        {
            var terrain = map.transform.Find("BigMapScaleRoot/BigMapRoot");
            if (terrain)
            {
                HideMapEffect(terrain.Find("Fog"));
                var clouds = terrain.Find("Cloud");
                if (clouds) Hide(clouds.gameObject);

                var zones = terrain.Find("BigMapSpeEffects");
                if (zones)
                {
                    for (int i = 0; i < zones.childCount; i++)
                    {
                        var zone = zones.GetChild(i);
                        // Poison and illness mark gameplay hazards unrelated to weather.
                        if (zone.name == "Cold" || zone.name == "Hot")
                            HideMapEffect(zone.Find("SpeEffect"));
                    }
                }
                processedMap = map;
            }
        }

    }

    private static void HideMapEffect(Transform effect)
    {
        if (!effect) return;
        foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            if (!renderer.forceRenderingOff) {
                suppressed.Add(renderer);
                renderer.forceRenderingOff = true;
            }
        Hide(effect.gameObject);
    }

    private static void ReleaseWeather()
    {
        if (hideToken)
        {
            if (hiddenController) hiddenController.SetWeatherSpeActive(true, hideToken);
            Object.Destroy(hideToken);
            hideToken = null;
        }
        if (changedExposure && hiddenController && hiddenController.currentExposure == 0f)
            hiddenController.SetExposure(exposure);
        changedExposure = false;
        hiddenController = null;
    }
}
