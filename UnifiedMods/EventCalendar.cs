using LongYinPreferences;
using System;
using System.Globalization;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace LongYinControls;

internal static class EventCalendar
{
    internal static bool Installed { get; private set; }
    [ThreadStatic] static IntPtr scheduler;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        var type = typeof(WorldEventController);
        HarmonyMethod Hook(string name) => new(typeof(EventCalendar), name);
        try {
            harmony.Patch(AccessTools.DeclaredMethod(type, nameof(WorldEventController.ManageWorldEvent), Type.EmptyTypes),
                prefix: Hook(nameof(EnterCalendar)), finalizer: Hook(nameof(RestoreScope)));
            harmony.Patch(AccessTools.DeclaredMethod(type, nameof(WorldEventController.CreateWorldEvent),
                    new[] { typeof(WorldEventDataBase) }),
                prefix: Hook(nameof(BeforeTemplate)), finalizer: Hook(nameof(RestoreScope)));
            Installed = true;
        } catch (Exception ex) {
            MelonLogger.Warning($"Penimpaan jadwal Event {PanelShortcut.Label} tidak tersedia: {ex}");
        }
    }

    static void EnterCalendar(WorldEventController __instance, out IntPtr __state)
    {
        __state = scheduler;
        scheduler = __instance.Pointer;
    }

    static void RestoreScope(IntPtr __state) => scheduler = __state;

    // Keep at most one scalar per type in the world's saved string dictionary. There is
    // no EventData reference to fix up. A past date is inert and can be overwritten.
    internal static string Key(int type) => $"UnifiedMods.CityEvents.v1.{type}";
    internal static string Stamp(WorldEventDataBase template, long dueElapsed)
    {
        var start = template.startTime;
        return FormattableString.Invariant($"{start.year}/{start.month}/{start.day}:{template.repeatDay}:{dueElapsed}:");
    }

    internal static bool UniqueTemplate(WorldEventController controller, WorldEventDataBase template)
    {
        var list = controller.worldEventDataBase;
        int matches = 0;
        for (int i = 0; list != null && i < list.Count; i++) {
            var entry = list[i];
            if (entry?.id != template.id) continue;
            if (entry.Pointer != template.Pointer) return false;
            matches++;
        }
        return matches == 1;
    }

    // ManageWorldEvent ignores the return of the scheduled template factory. Mask the
    // scope during each factory call so nested plot/random calls keep their usual result.
    static bool BeforeTemplate(WorldEventController __instance, WorldEventDataBase __0, out IntPtr __state)
    {
        __state = scheduler;
        scheduler = IntPtr.Zero;
        if (!Installed || __state != __instance.Pointer || __0 == null || (__0.id != 1 && __0.id != 3))
            return true;
        try {
            var world = CityEvents.CurrentWorld();
            var log = world?.PlotEventLog;
            var key = Key(__0.id);
            if (world?.worldTime == null || log == null || !log.HaveKey(key)) return true;
            if (!CityEvents.SupportedTemplate(__0, __0.id) || !UniqueTemplate(__instance, __0)) return true;
            int elapsed = world.worldTime.DeltaDay(__0.startTime);
            if (elapsed < 0 || elapsed % __0.repeatDay != 0) return true;
            string stamp = Stamp(__0, elapsed);
            string saved = log.Get(key);
            if (saved == null || !saved.StartsWith(stamp, StringComparison.Ordinal) ||
                !int.TryParse(saved.AsSpan(stamp.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int city))
                return true;
            MelonLogger.Msg($"[Event {PanelShortcut.Label}] Jadwal {CityEvents.TypeName(__0.id)} diganti oleh gelaran kota #{city}, " +
                $"tanggal {world.worldTime.year}/{world.worldTime.month}/{world.worldTime.day}.");
            return false;
        } catch (Exception ex) {
            MelonLogger.Warning($"Jadwal Event {PanelShortcut.Label} tidak dapat dicocokkan: {ex}");
            return true;
        }
    }
}
