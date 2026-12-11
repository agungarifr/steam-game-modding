using HarmonyLib;
using Il2Cpp;
using LongYinPreferences;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LongYinControls;

internal static class BreakthroughChoices
{
    static MelonPreferences_Entry<bool> enabled;
    static BreakThroughController owner;
    static RectTransform root, extra;
    static readonly RectTransform[] slots = new RectTransform[5];
    static readonly Vector2[] positions = new Vector2[4];
    static readonly Vector3[] scales = new Vector3[4];
    static int count;
    static float cardWidth;
    static int screenWidth, screenHeight;

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        enabled = Prefs.Switch("BreakthroughChoices");
        var type = typeof(BreakThroughController);
        harmony.Patch(AccessTools.DeclaredMethod(type, nameof(BreakThroughController.StartShowBreakChoice)),
            prefix: Hook(nameof(Prepare)), postfix: Hook(nameof(CountCreated)));
        harmony.Patch(AccessTools.DeclaredMethod(type, nameof(BreakThroughController.ChoiceNum)),
            postfix: Hook(nameof(ChoiceCount)));
        harmony.Patch(AccessTools.DeclaredMethod(type, nameof(BreakThroughController.UnshowBreakThroughPanel)),
            postfix: Hook(nameof(Closed)));
    }

    static HarmonyMethod Hook(string name) => new(typeof(BreakthroughChoices), name);

    static void Prepare(BreakThroughController __instance)
    {
        Restore();
        if (!enabled.Value || !__instance.breakThroughPos || !__instance.breakThroughChoiceIconPrefab) return;
        root = __instance.breakThroughPos.GetComponent<RectTransform>();
        var prefab = __instance.breakThroughChoiceIconPrefab.GetComponent<RectTransform>();
        if (!root || !prefab || prefab.rect.width <= 0 || root.Find("4")) return;
        for (int i = 0; i < 4; i++) {
            var child = root.Find(i.ToString());
            var slot = child ? child.GetComponent<RectTransform>() : null;
            if (!slot || slot.childCount != 0) return;
            slots[i] = slot;
            positions[i] = slot.anchoredPosition;
            scales[i] = slot.localScale;
        }

        count = (int)Prefs.ChoiceCards.Value;
        owner = __instance;
        cardWidth = prefab.rect.width;
        if (count == 5) {
            extra = Object.Instantiate(slots[0].gameObject, root, false).GetComponent<RectTransform>();
            extra.name = "4";
            slots[4] = extra;
        }
        Fit();
    }

    internal static void OnScreenResize()
    {
        if (owner && (screenWidth != Screen.width || screenHeight != Screen.height)) Fit();
    }

    static void Fit()
    {
        screenWidth = Screen.width;
        screenHeight = Screen.height;
        if (count == 0) return;
        var canvas = root.GetComponentInParent<Canvas>().rootCanvas;
        var rect = canvas.GetComponent<RectTransform>();
        var left = root.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.xMin,0,0))).x;
        var right = root.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.xMax,0,0))).x;
        float stride = cardWidth + 50f;
        float available = 2 * Mathf.Min(-left,right) - 32f;
        float scale = Mathf.Clamp(available / (count * stride), .01f, 1f);
        for (int i = 0; i < count; i++) {
            slots[i].anchoredPosition = new Vector2((i - (count - 1) * .5f) * stride * scale, 0);
            slots[i].localScale = scales[0] * scale;
        }
    }

    static void CountCreated(BreakThroughController __instance)
    {
        if (!owner || owner != __instance) return;
        // The native generator stops early when its eligible reward pool is exhausted.
        // Its delayed click-enabling loop still calls ChoiceNum and dereferences child zero.
        int actual = 0;
        while (actual < count && slots[actual].childCount > 0) actual++;
        if (actual == count) return;
        count = actual;
        Fit();
    }

    static void ChoiceCount(BreakThroughController __instance, ref int __result)
    {
        if (owner && owner == __instance) __result = count;
    }

    static void Closed(BreakThroughController __instance)
    {
        if (owner && owner == __instance) Restore();
    }

    static void Restore()
    {
        if (owner) {
            for (int i = 0; i < 4; i++) {
                if (!slots[i]) continue;
                slots[i].anchoredPosition = positions[i];
                slots[i].localScale = scales[i];
            }
        }
        // Native close clears only slots 0..3. Remove our slot and its card together.
        if (extra) {
            extra.gameObject.SetActive(false);
            extra.SetParent(null,false);
            Object.Destroy(extra.gameObject);
        }
        extra = null;
        owner = null;
        root = null;
    }
}
