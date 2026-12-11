"""Player panel values and their conversions in the installed IL2CPP build."""
import math

GROUPS = {
    "Serangan": {
        "65": "Dodge", "68": "Counter Attack", "70": "Combo", "64": "Accuracy",
        "66": "Critical Hit", "67": "Anti-Crit", "69": "Anti-Counter",
        "71": "Anti-Combo", "60": "Damage", "63": "Action Speed",
    },
    "Pertahanan & gerak": {
        "61": "Armor", "74": "Damage Resistance", "77": "Injury Resistance",
        "75": "Debuff Chance", "76": "Debuff Resistance", "72": "EXP Gain",
        "166": "Move Range",
    },
    "Vital & pemulihan": {
        "baseHp": "Base Max HP (bonus dasar)", "57": "Max HP",
        "baseMp": "Base Max Mana (bonus dasar)", "59": "Max MP",
        "58": "Max Stamina", "73": "Recovery Rate",
        "152": "Recovery HP per ronde", "153": "Recovery MP per ronde",
    },
    "Keterampilan": {
        "24": "Pengobatan", "25": "Ilmu racun", "26": "Pengetahuan",
        "27": "Retorika", "28": "Penebangan", "29": "Bercocok tanam",
        "30": "Penempaan", "31": "Peracikan obat", "32": "Memasak",
    },
}
STATS = {k: v for group in GROUPS.values() for k, v in group.items()}
SKILLS = {key: index for index, key in enumerate(GROUPS["Keterampilan"])}
PERCENT = {str(i) for i in range(63, 78)} | {"60", "152", "153"}
BASE_CAP = {"57": "baseHp", "59": "baseMp"}
# Max before injury, effective max, current pool, initial pool, game minimum,
# scaling fight-skill index, and injury used by CountHeroData.
CAPS = {
    "57": ("maxhp", "realMaxHp", "hp", 50, 10, 2, "externalInjury"),
    "59": ("maxMana", "realMaxMana", "mana", 100, 20, 0, "internalInjury"),
    "58": ("maxPower", "realMaxPower", "power", 100, 10, None, "internalInjury"),
}
MOVE_THRESHOLDS = (0, 20, 40, 70, 110, 160, 220, 290, 370, 460, 560, 999999)
WEIGHT_SPEED = (1.3, 1.2, 1.1, 1.0, 0.9, 0.8)


def unit(key):
    if key in ("152", "153"):
        return "% maks/ronde"
    if key in PERCENT:
        return "%"
    return "petak" if key == "166" else "poin"


def stamina_effects(current, maximum):
    exhaustion = min(0, current - 50) * 0.01
    excess = 0 if current < 50 else max(0, current - maximum) * 0.005
    return {"65": exhaustion, "64": excess, "70": exhaustion + excess}


class CharacterStats:
    def __init__(self, player):
        self.player = player
        self.base = player["baseAddData"]["heroSpeAddData"]
        self.total = player["totalAddData"]["heroSpeAddData"]

    def base_move(self):
        agility = self.player["totalAttri"][1] + self.player["totalFightSkill"][1]
        return max(1, sum(agility >= threshold for threshold in MOVE_THRESHOLDS))

    def speed_factor(self):
        weight = self.player["nowEquipment"]["equipmentWeight"]
        capacity = max(1, self.total.get("207", 0))
        level = min(5, max(0, math.floor(5 * weight / capacity)))
        return WEIGHT_SPEED[level]

    def shown(self, key):
        if key in CAPS:
            return self.player[CAPS[key][0]]
        if key in ("baseHp", "baseMp"):
            return self.base.get("57" if key == "baseHp" else "59", 0)
        if key in SKILLS:
            return self.player["totalLivingSkill"][SKILLS[key]]
        if key == "61":
            return self.player["armor"]
        value = self.total.get(key, 0)
        if key == "166":
            return int(self.base_move() + value)
        if key in ("74", "77"):
            value = min(value, 0.85)
        return value * 100

    def plan(self, targets):
        """Return persistent bonuses, aggregate modifiers, and derived save fields."""
        base_updates, total_updates, fields = {}, {}, {}

        indirect = {}

        def change(key, new_total, slope=1):
            delta = new_total - self.total.get(key, 0) - indirect.get(key, 0)
            if not slope:
                raise ValueError(f"Pengali {STATS[key]} di karakter ini nol.")
            base_updates[key] = self.base.get(key, 0) + delta / slope
            total_updates[key] = new_total

        for key, (maximum, effective, pool, initial, floor, skill, injury) in CAPS.items():
            alias = BASE_CAP.get(key)
            if key not in targets and alias not in targets:
                continue
            scale = 1 if skill is None else 1 + self.player["totalFightSkill"][skill] / 100
            if scale <= 0:
                raise ValueError(f"Pengali {STATS[key]} pada karakter ini tidak positif.")
            if key in targets and targets[key] < floor:
                raise ValueError(f"Minimum {STATS[key]} di game adalah {floor}.")
            if alias in targets:
                delta = targets[alias] - self.base.get(key, 0)
                new_total = self.total.get(key, 0) + delta
                cap = max(floor, (initial + new_total) * scale)
                if key in targets and not math.isclose(targets[key], cap, rel_tol=1e-6, abs_tol=1e-5):
                    raise ValueError(f"{STATS[alias]} dan {STATS[key]} saling terkait. Isi salah satu target.")
            else:
                cap = targets[key]
                new_total = cap / scale - initial

            change(key, new_total)
            fields[maximum] = cap
            injury_rate = (2 * self.player[injury] + self.player["poisonInjury"]) / 400
            limit = max(floor, cap * (1 - injury_rate))
            fields[effective] = limit
            if self.player[pool] > limit:
                fields[pool] = limit

        if "maxPower" in fields:
            current = self.player["power"]
            old = stamina_effects(current, self.player["maxPower"])
            new = stamina_effects(fields.get("power", current), fields["maxPower"])
            for key in old:
                delta = new[key] - old[key]
                if delta:
                    indirect[key] = delta
                    total_updates[key] = self.total.get(key, 0) + delta

        for key, value in targets.items():
            if key in CAPS or key in BASE_CAP.values():
                continue
            if key in SKILLS:
                index = SKILLS[key]
                bonus = value - self.player["baseLivingSkill"][index]
                if value < 0 or not bonus.is_integer() or abs(bonus) >= 2**31:
                    raise ValueError(f"{STATS[key]} memakai kenaikan poin bulat dari skill dasar.")
                change(key, bonus)
                fields[("totalLivingSkill", index)] = value
            elif key == "61":
                factor = 1 + self.total.get("62", 0)
                if not factor:
                    raise ValueError("Bonus Armor saat ini menghasilkan pengali nol.")
                change(key, value / factor)
                fields["armor"] = value
            elif key == "166":
                if not value.is_integer() or not 0 <= value < 2**31:
                    raise ValueError("Move Range perlu jumlah petak bulat yang positif atau nol.")
                change(key, value - self.base_move())
            else:
                if key in ("74", "77") and value > 85:
                    raise ValueError(f"Batas {STATS[key]} di panel game adalah 85%.")
                change(key, value / 100, self.speed_factor() if key == "63" else 1)
        return base_updates, total_updates, fields
