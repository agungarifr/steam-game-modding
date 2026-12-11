using HarmonyLib;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;

namespace LongYinControls;

// PlotController.FreshAuctionItem compares WorldData.monthFreshAuctionTime with a
// hardcoded 3 before offering a restock. That counter is the real state: it is
// incremented by FreshAuctionItemSure and zeroed by GameController.ChangeMonth.
// Only the value this one comparison sees is swapped, so the count kept in the
// save stays honest: below the configured limit the guard reads 0, at or above
// it the native threshold (or the real count once it is larger) makes the keeper
// refuse with his own message.
internal static class AuctionRestock
{
    private const int NativeLimit = 3;
    private static MelonPreferences_Entry<bool> enabled;
    private static WorldData savedWorld;
    private static int savedCount;
    private static int fakeCount;
    private static bool faked;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        enabled = Prefs.Switch("AuctionRestock");
        harmony.Patch(AccessTools.DeclaredMethod(typeof(PlotController), nameof(PlotController.FreshAuctionItem)),
            prefix: Hook(nameof(BeforeRestock)), finalizer: Hook(nameof(RestoreCount)));
    }

    private static HarmonyMethod Hook(string name) => new(typeof(AuctionRestock), name);

    private static void BeforeRestock()
    {
        faked = false;
        if (!enabled.Value) return;
        var controller = GameController.Instance;
        var world = controller ? controller.worldData : null;
        if (world == null) return;
        int count = world.monthFreshAuctionTime;
        int limit = (int)Prefs.AuctionRestock.Value;
        bool allowed = count < limit;
        // At the limit the keeper already refuses on his own; only a limit below
        // the native 3 has to be pushed up to the threshold to trigger it.
        if (!allowed && count >= NativeLimit) return;
        savedWorld = world;
        savedCount = count;
        fakeCount = allowed ? 0 : NativeLimit;
        faked = true;
        world.monthFreshAuctionTime = fakeCount;
    }

    private static void RestoreCount()
    {
        if (!faked) return;
        faked = false;
        if (savedWorld == null) return;
        // Put the real count back; a confirmation that ran inside the call keeps
        // its own increment by carrying the difference over.
        int delta = savedWorld.monthFreshAuctionTime - fakeCount;
        savedWorld.monthFreshAuctionTime = savedCount + delta;
        savedWorld = null;
    }
}
