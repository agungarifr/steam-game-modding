using System;
using Il2Cpp;

namespace LongYinStats;

internal sealed record Stat(int Id, string Name, bool DisplayPercent = false)
{
    internal bool IsSkill => Id >= 24 && Id <= 32;
    internal bool IsPercent => DisplayPercent || Id == 60 || (Id >= 63 && Id <= 77) || Id == 152 || Id == 153;
    internal int BonusId => Id == -57 ? 57 : Id == -59 ? 59 : Id;
    internal string Unit => IsPercent ? "%" : Id == 166 ? " petak" : "";
}

internal static class LiveStats
{
    internal static readonly Stat[][] Groups = {
        new Stat[] { new(65,"Dodge"), new(68,"Counter Attack"), new(70,"Combo"), new(64,"Accuracy"),
            new(66,"Critical Hit"), new(67,"Anti-Crit"), new(69,"Anti-Counter"), new(71,"Anti-Combo"),
            new(60,"Damage"), new(63,"Action Speed") },
        new Stat[] { new(61,"Armor"), new(74,"Damage Resistance"), new(77,"Injury Resistance"),
            new(75,"Debuff Chance"), new(76,"Debuff Resistance"), new(72,"EXP Gain"), new(166,"Move Range") },
        new Stat[] { new(57,"Max HP"), new(59,"Max MP"), new(58,"Max Stamina"), new(73,"Recovery Rate"),
            new(152,"HP Recovery / ronde"), new(153,"MP Recovery / ronde"), new(-57,"Base Max HP (bonus)"), new(-59,"Base Max MP (bonus)") },
        new Stat[] { new(24,"Pengobatan"), new(25,"Ilmu racun"), new(26,"Pengetahuan"), new(27,"Retorika"),
            new(28,"Penebangan"), new(29,"Bercocok tanam"), new(30,"Penempaan"), new(31,"Peracikan obat"), new(32,"Memasak") }
    };

    internal static HeroData Player()
    {
        var controller = GameController.Instance;
        var world = controller ? controller.worldData : null;
        if (world?.HerosDict == null || !world.HerosDict.ContainsKey(0)) return null;
        var hero = world.Player();
        return hero != null && hero.heroID == 0 ? Ready(hero) : null;
    }

    internal static HeroData Ready(HeroData hero) =>
        hero != null && hero.baseAddData != null && hero.totalAddData != null
            && hero.totalLivingSkill?.Count >= 9 && hero.totalFightSkill?.Count >= 3 ? hero : null;

    internal static float Read(HeroData hero, Stat stat)
    {
        if (stat.IsSkill) return hero.totalLivingSkill[stat.Id - 24];
        return stat.Id switch {
            -57 or -59 => hero.baseAddData.Get(stat.BonusId),
            57 => hero.maxhp, 58 => hero.maxPower, 59 => hero.maxMana,
            61 => hero.armor, 166 => hero.GetMoveRange(),
            74 or 77 => 100 * Math.Min(.85f, hero.totalAddData.Get(stat.Id)),
            _ => 100 * hero.totalAddData.Get(stat.Id)
        };
    }

    private static float BonusDelta(HeroData hero, Stat stat, float target)
    {
        var total = hero.totalAddData;
        float shown = Read(hero, stat);
        if (stat.IsSkill || stat.Id == 166) {
            float delta = target - shown;
            if (target < 0 || Math.Abs(delta - MathF.Round(delta)) > .0001f || Math.Abs(delta) >= int.MaxValue)
                throw new ArgumentException("Pakai perubahan poin bulat dengan target positif atau nol.");
            return MathF.Round(delta);
        }
        if (stat.Id == 74 || stat.Id == 77) {
            if (target > 85) throw new ArgumentException("Batas stat ini 85%.");
        }
        if (stat.Id >= 57 && stat.Id <= 59) {
            float min = stat.Id == 59 ? 20 : 10;
            if (target < min) throw new ArgumentException($"Minimum stat ini {min}.");
            float scale = stat.Id == 58 ? 1 : 1 + hero.totalFightSkill[stat.Id == 57 ? 2 : 0] / 100;
            if (scale <= 0) throw new ArgumentException("Pengali kapasitas karakter nol.");
            return target / scale - (stat.Id == 57 ? 50 : 100) - total.Get(stat.Id);
        }
        if (stat.Id == 61) {
            float scale = 1 + total.Get(62);
            if (scale == 0) throw new ArgumentException("Pengali armor karakter nol.");
            return target / scale - total.Get(61);
        }
        if (stat.Id < 0) return target - shown;
        float fraction = target / 100 - total.Get(stat.Id);
        if (stat.Id == 63) {
            int weight = Math.Clamp(hero.GetEquipmentWeightLv(), 0, 5);
            return fraction / (1.3f - .1f * weight);
        }
        return fraction;
    }

    internal static float Apply(HeroData hero, Stat stat, float target)
    {
        if (!float.IsFinite(target)) throw new ArgumentException("Masukkan angka yang valid.");
        if (Read(hero, stat) == target) return target;
        var game = GameController.Instance;
        var bonuses = hero.baseAddData;
        float previous = bonuses.Get(stat.BonusId);
        float next = previous + BonusDelta(hero, stat, target);
        if (!float.IsFinite(next)) throw new ArgumentException("Nilai terlalu besar.");
        var hp = hero.hp; var mana = hero.mana; var power = hero.power;
        try {
            bonuses.Set(stat.BonusId, next);
            game.CountHeroData(hero, false);
            float actual = Read(hero, stat);
            if (!float.IsFinite(actual) || Math.Abs(actual - target) > Math.Max(.001f, Math.Abs(target) * .000002f))
                throw new ArgumentException("Game membatasi target ini. Perubahan dibatalkan.");
            hero.heroDetailDirty = true;
            return actual;
        } catch {
            bonuses.Set(stat.BonusId, previous);
            hero.hp = hp; hero.mana = mana; hero.power = power;
            game.CountHeroData(hero, false);
            throw;
        }
    }
}
