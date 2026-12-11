"""Edit the player's combat modifiers in a LongYinLiZhiZhuan Hero save."""
import fcntl
import gzip
import hashlib
import json
import math
import os
import re
import tempfile
from contextlib import contextmanager
from datetime import datetime
from decimal import Decimal, InvalidOperation
from pathlib import Path

from character_stats import CharacterStats, STATS

DECODER = json.JSONDecoder()
SPACE = re.compile(r"[ \r\n\t]*")
LAYERS = ("baseAddData", "totalAddData")


def skip(text, pos):
    return SPACE.match(text, pos).end()


def expect(text, pos, char):
    pos = skip(text, pos)
    if text[pos:pos + 1] != char:
        raise ValueError("Struktur JSON Hero tidak dikenali.")
    return skip(text, pos + 1)


def player_record(text):
    pos = expect(text, 0, "[")
    player = None
    while text[pos:pos + 1] != "]":
        record, end = DECODER.raw_decode(text, pos)
        if record is not None and not isinstance(record, dict):
            raise ValueError("Isi Hero bukan daftar karakter.")
        if record is not None and type(record.get("heroID")) is int and record["heroID"] == 0:
            if player is not None:
                raise ValueError("Ada dua karakter dengan heroID 0.")
            player = (pos, record)
        pos = skip(text, end)
        if text[pos:pos + 1] == "]":
            break
        pos = expect(text, pos, ",")
        if text[pos:pos + 1] == "]":
            raise ValueError("Daftar karakter tidak valid.")
    if skip(text, pos + 1) != len(text) or player is None:
        raise ValueError("Save tidak lengkap atau karakter pemain tidak ditemukan.")
    return player


def object_members(text, pos):
    """Return spans of direct JSON members, ignoring identically named nested keys."""
    pos = expect(text, pos, "{")
    members = {}
    while text[pos] != "}":
        key, end = DECODER.raw_decode(text, pos)
        if key in members:
            raise ValueError("Ada kunci ganda di data karakter.")
        start = expect(text, end, ":")
        _, end = DECODER.raw_decode(text, start)
        members[key] = (start, end)
        pos = skip(text, end)
        if text[pos] == "}":
            break
        pos = expect(text, pos, ",")
    return members


def pct(value):
    return format((Decimal(str(value)) * 100).normalize(), "f")


def number(value):
    if type(value) not in (float, int) or not math.isfinite(value):
        raise ValueError("Nilai stat di save tidak valid.")
    return Decimal(str(value))


def as_game_number(value):
    # Unity uses System.Single for these values.
    if not value.is_finite() or abs(value) > Decimal("3.4028234e38"):
        raise ValueError("Angka di luar rentang yang bisa dibaca game.")
    return float(value)


class HeroSave:
    def __init__(self, path):
        self.path = Path(path)
        self.raw = self.path.read_bytes()
        self.digest = hashlib.sha256(self.raw).hexdigest()
        self.text = self.raw.decode("utf-8-sig")
        pos, player = player_record(self.text)
        self.name = player.get("heroName", "")
        self.attributes = player.get("baseAttri", [])
        self.spans = {}
        self.values = {}
        members = object_members(self.text, pos)
        self.members = members
        for layer in LAYERS:
            wrapper = player.get(layer)
            if not isinstance(wrapper, dict) or not isinstance(wrapper.get("heroSpeAddData"), dict):
                raise ValueError(f"Bagian {layer} di save tidak dikenali.")
            self.values[layer] = wrapper["heroSpeAddData"]
            nested = object_members(self.text, members[layer][0])
            self.spans[layer] = nested["heroSpeAddData"]
            for key in STATS:
                number(self.values[layer].get(key, 0))
        self.stats = CharacterStats(player)

    def total(self, key):
        return self.values["totalAddData"].get(key, 0)

    def edited(self, targets):
        parsed = {}
        changed = {}
        for key, entry in targets.items():
            if key not in STATS:
                raise ValueError("Stat ini tidak didukung.")
            try:
                value = Decimal(str(entry).strip().replace(",", "."))
                target = as_game_number(value)
            except (ValueError, InvalidOperation, OverflowError) as exc:
                raise ValueError(f"{STATS[key]} perlu angka yang valid.") from exc
            parsed[key] = target
            if not math.isclose(target, self.stats.shown(key), rel_tol=1e-12, abs_tol=0):
                changed[key] = target
        if not changed:
            return self.raw
        # Linked inputs still constrain each other when one equals its old value.
        for family in (("57", "baseHp"), ("59", "baseMp"), ("58", "64", "65", "70")):
            if family[0] in changed or (len(family) == 2 and family[1] in changed):
                changed.update((key, parsed[key]) for key in family if key in parsed)
        base, total, fields = self.stats.plan(changed)
        updates = dict(zip(LAYERS, (base, total)))
        # Preserve exact bytes for unrelated fields, skill entries and NPCs.
        patches = []
        for field, value in fields.items():
            if isinstance(field, tuple):
                name, index = field
                start = expect(self.text, self.members[name][0], "[")
                for _ in range(index):
                    _, end = DECODER.raw_decode(self.text, start)
                    start = expect(self.text, end, ",")
                _, end = DECODER.raw_decode(self.text, start)
            else:
                start, end = self.members[field]
            patches.append((start, end, json.dumps(as_game_number(number(value)))))
        for layer, values in updates.items():
            start, end = self.spans[layer]
            members = object_members(self.text, start)
            missing = {}
            for key, value in values.items():
                value = as_game_number(number(value))
                if key in members:
                    patches.append((*members[key], json.dumps(value, allow_nan=False)))
                else:
                    missing[key] = value
            if missing:
                extra = json.dumps(missing, separators=(",", ":"), allow_nan=False)[1:-1]
                patches.append((end - 1, end - 1, ("," if members else "") + extra))
        parts = []
        cursor = 0
        for start, end, replacement in sorted(patches):
            parts.extend((self.text[cursor:start], replacement))
            cursor = end
        parts.append(self.text[cursor:])
        result = "".join(parts)
        encoding = "utf-8-sig" if self.raw.startswith(b"\xef\xbb\xbf") else "utf-8"
        return result.encode(encoding)


@contextmanager
def slot_lock(slot):
    fd = os.open(slot, os.O_RDONLY)
    try:
        fcntl.flock(fd, fcntl.LOCK_EX)
        yield
    finally:
        os.close(fd)


def check_current(save):
    if hashlib.sha256(save.path.read_bytes()).hexdigest() != save.digest:
        raise ValueError("Slot berubah sejak dibuka. Klik Muat ulang sebelum mengedit.")


def replace_hero(save, data):
    with tempfile.NamedTemporaryFile(dir=save.path.parent, prefix=".stat-editor-", delete=False) as temp:
        temp_path = Path(temp.name)
        try:
            temp.write(data)
            temp.flush()
            os.fsync(temp.fileno())
            os.fchmod(temp.fileno(), save.path.stat().st_mode & 0o777)
            check_current(save)
            os.replace(temp_path, save.path)
        finally:
            temp_path.unlink(missing_ok=True)


def backup_folder(save, backups):
    return Path(backups) / save.path.parent.name


def commit(save, targets, backups):
    new_data = save.edited(targets)
    if new_data == save.raw:
        return None
    folder = backup_folder(save, backups)
    with slot_lock(save.path.parent):
        check_current(save)
        folder.mkdir(parents=True, exist_ok=True)
        stamp = datetime.now().strftime("%Y%m%d-%H%M%S-%f")
        after = hashlib.sha256(new_data).hexdigest()
        backup = folder / f"{stamp}_{save.digest}_{after}.gz"
        with tempfile.NamedTemporaryFile(dir=folder, delete=False) as temp:
            tmp = Path(temp.name)
            try:
                with gzip.GzipFile(fileobj=temp, mode="wb", compresslevel=1) as stream:
                    stream.write(save.raw)
                temp.flush()
                os.fsync(temp.fileno())
                os.replace(tmp, backup)
            finally:
                tmp.unlink(missing_ok=True)
        replace_hero(save, new_data)
    return backup


def previous_backup(save, backups):
    matches = backup_folder(save, backups).glob(f"*_*_{save.digest}.gz")
    return max(matches, default=None)


def undo(save, backups):
    with slot_lock(save.path.parent):
        check_current(save)
        backup = previous_backup(save, backups)
        if backup is None:
            raise ValueError("Belum ada edit yang bisa diurungkan untuk versi save ini.")
        with gzip.open(backup, "rb") as stream:
            data = stream.read()
        if hashlib.sha256(data).hexdigest() != backup.name.split("_")[1]:
            raise ValueError("Isi backup gagal diverifikasi.")
        replace_hero(save, data)
