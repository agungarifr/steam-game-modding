using System;
using Il2Cpp;

namespace LongYinStats;

internal static class HorseStats
{
    private const int Speed = 0, Power = 1, Sprint = 2, Resist = 3, Bond = 5;
    internal const int CurrentStamina = 4;
    internal static readonly Stat[] Fields = {
        new(Speed, "Kecepatan dasar"), new(Power, "Daya tahan dasar"),
        new(Sprint, "Sprint dasar"), new(Resist, "Resistansi dasar"),
        new(CurrentStamina, "Stamina saat ini"), new(Bond, "Keakraban", DisplayPercent: true)
    };

    internal static float Read(HorseData horse, Stat stat) => stat.Id switch {
        Speed => horse.speed,
        Power => horse.power,
        Sprint => horse.sprint,
        Resist => horse.resist,
        CurrentStamina => horse.nowPower,
        Bond => horse.favorRate * 100f,
        _ => throw new ArgumentOutOfRangeException(nameof(stat))
    };

    internal static float Apply(HorseData horse, Stat stat, float target)
    {
        if (!float.IsFinite(target) || target < 0 || target >= int.MaxValue)
            throw new ArgumentException("Masukkan angka positif atau nol dalam jangkauan stat.");

        switch (stat.Id) {
            case Speed: horse.speed = target; break;
            case Power: horse.power = target; break;
            case Sprint: horse.sprint = target; break;
            case Resist: horse.resist = target; break;
            case CurrentStamina:
                float capacity = horse.MaxPower();
                if (target > capacity)
                    throw new ArgumentException($"Maksimum stamina tunggangan ini {capacity:0.###}.");
                horse.nowPower = target;
                break;
            case Bond:
                if (target > 100f) throw new ArgumentException("Keakraban kuda berkisar 0–100%.");
                horse.favorRate = target / 100f;
                break;
            default: throw new ArgumentOutOfRangeException(nameof(stat));
        }
        if (stat.Id == Power || stat.Id == Bond)
            horse.nowPower = Math.Min(horse.nowPower, horse.MaxPower());
        return Read(horse, stat);
    }
}
