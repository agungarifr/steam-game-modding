using System;
using System.IO;
using MelonLoader;
using MelonLoader.Utils;

namespace LongYinPreferences;

// Linked source. Each assembly resolves the same loader-owned entries by name.
internal static class Prefs
{
    static MelonPreferences_Category category;
    internal static MelonPreferences_Category Category {
        get {
            if (category != null) return category;
            category = MelonPreferences.GetCategory("LongYinUnifiedMods");
            if (category == null) {
                category = MelonPreferences.CreateCategory("LongYinUnifiedMods");
                category.SetFilePath(Path.Combine(MelonEnvironment.UserDataDirectory,"UnifiedMods.cfg"));
            }
            return category;
        }
    }

    internal static MelonPreferences_Entry<T> Entry<T>(string key, T initial) =>
        Category.GetEntry<T>(key) ?? Category.CreateEntry(key, initial);

    internal static MelonPreferences_Entry<bool> Switch(string mod) => Entry(mod + "_Enabled", true);
    internal static MelonPreferences_Entry<bool> EditorCommand => Category.GetEntry<bool>("OpenEditor") ??
        Category.CreateEntry("OpenEditor", false, is_hidden:true, dont_save_default:true);

    internal static readonly Number Favor = new("Favor", "Target favor", 100, 1, 100);
    internal static readonly Number ReadDays = new("ReadDays", "Hari baca", 0, 0, 1, true);
    internal static readonly Number Reading = new("Reading", "EXP membaca", 99999, 0, 999999);
    internal static readonly Number Lessons = new("Lessons", "Sisa pelajaran", 1, 1, 99, true);
    internal static readonly Number NpcUses = new("NpcUses", "Sisa bimbingan", 999, 1, 999, true);
    internal static readonly Number Interval = new("Interval", "Interval (detik)", .25f, .05f, 5);
    internal static readonly Number Hits = new("Hits", "Jumlah hit", 1, 0, 2, true);
    internal static readonly Number PracticeScore = new("PracticeScore", "Skor latihan", 99999, 0, 999999);
    internal static readonly Number PracticeDays = new("PracticeDays", "Hari latihan", 0, 0, 99, true);
    internal static readonly Number AuctionRestock = new("AuctionRestock", "Batas restock", 99, 1, 99, true);
    internal static readonly Number Mode = new("Mode", "Tipe breakthrough", 2, 0, 2, true);
    internal static readonly Number ChoiceCards = new("ChoiceCards", "Jumlah kartu", 5, 3, 5, true);
    internal static readonly Number BreakDays = new("RelentlessDays", "Hari breakthrough", 0, 0, 1, true);
    internal static readonly Number Score = new("Score", "Skor", 99999, 0, 999999);

    internal sealed class Number
    {
        internal readonly string Key, Label;
        internal readonly float Default, Min, Max;
        internal readonly bool Integral;
        MelonPreferences_Entry<float> real;
        MelonPreferences_Entry<int> integer;
        internal Number(string key, string label, float initial, float min, float max, bool integral=false)
        { Key=key; Label=label; Default=initial; Min=min; Max=max; Integral=integral; }
        internal float Value {
            get {
                float raw = Integral ? (integer ??= Entry(Key,(int)Default)).Value : (real ??= Entry(Key,Default)).Value;
                return float.IsFinite(raw) ? Math.Clamp(raw,Min,Max) : Default;
            }
            set {
                float valid = float.IsFinite(value) ? Math.Clamp(value,Min,Max) : Default;
                if (Integral) (integer ??= Entry(Key,(int)Default)).Value = (int)valid;
                else (real ??= Entry(Key,Default)).Value = valid;
            }
        }
    }
}
