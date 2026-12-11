"""Read-only evidence checks; does NOT load or execute the Windows game.
Requires pefile, capstone and UnityPy. Run from any directory.
"""
from pathlib import Path
import hashlib
import io
import csv
import struct
from collections import Counter
import pefile
import capstone
import UnityPy

root = Path(__file__).resolve().parent.parent
binary = root / 'GameAssembly.dll'
digest = hashlib.sha256(binary.read_bytes()).hexdigest()
assert digest == 'ae5d88363f8a32de32a6d387fb2815bfe20f95036cde9578c564227858eca079', 'Different game binary: re-investigate RVAs.'
print('PASS: exact inspected GameAssembly SHA256', digest)
pe = pefile.PE(str(binary))
dis = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
dis.detail = True

def has_call(start, size, target):
    return any(i.mnemonic == 'call' and i.operands[0].type == capstone.CS_OP_IMM
               and i.operands[0].imm == target for i in dis.disasm(pe.get_data(start, size), start))

for start, size, target, description in [
    (0x18AC340, 0x123, 0x18B1B70, 'monthly building refresh -> per-area building refresh'),
    (0x18B1B70, 0x75A, 0x188AB60, 'building refresh -> GenerateShopItem'),
    (0x188AB60, 0x718, 0x1888DD0, 'vanilla shop -> random item generator'),
    (0x1888DD0, 0x82C, 0x187C350, 'random item -> book generator'),
    (0xA23B60, 0x102, 0xA20080, 'SetBookData -> native CountValueAndWeight'),
    (0x927350, 0x17D, 0x819690, 'building shop -> normal trade UI'),
    (0xA2B8F0, 0x5E3, 0xA2C1F0, 'virtualized list refresh -> ResetSortType'),
]:
    assert has_call(start, size, target), description
    print('PASS:', description)

constants = []
for ins in dis.disasm(pe.get_data(0xA203A4, 0x48), 0xA203A4):
    for operand in ins.operands:
        if operand.type == capstone.CS_OP_MEM and operand.mem.base == capstone.x86.X86_REG_RIP:
            constants.append(struct.unpack('<f', pe.get_data(ins.address + ins.size + operand.mem.disp, 4))[0])
for expected in (2., 500., .2, 1.):
    assert any(abs(x - expected) < .00001 for x in constants), ('native book price constant', expected)
print('PASS: native book pricing constants 500, 2, 0.2, 1')

assets = {}
env = UnityPy.load(str(root / 'LongYinLiZhiZhuan_Data/resources.assets'))
for obj in env.objects:
    if obj.type.name != 'TextAsset':
        continue
    asset = obj.read()
    if asset.m_Name in ('BuildingData', 'KungFuData'):
        assets[asset.m_Name] = list(csv.DictReader(io.StringIO(asset.m_Script.lstrip('﻿'))))
academy = next(r for r in assets['BuildingData'] if r['id'] == '74')
assert academy['名字'] == '应天书院'
assert academy['限制区域0通用1城镇2门派'] == '67'
assert academy['商店设置'] == '2000-15-1-3'
assert academy['互动选项'] == '秘籍--ShowBuildingShop'
print('PASS: Academy building=74, area=67, native shop config=2000-15-1-3')
eligible = [r for r in assets['KungFuData'] if r['隐藏'] == '0' and int(r['id']) >= 0 and r['名字']]
counts = Counter(int(r['等级']) for r in eligible)
assert len(eligible) == 1043 and len({r['id'] for r in eligible}) == 1043
assert counts == Counter({5: 71, 4: 168, 3: 180, 2: 225, 1: 225, 0: 174})
assert next(r for r in eligible if r['id'] == '0')['名字'] == '吐纳法'
print('PASS: 1043 visible base-data skills; tier counts:', dict(sorted(counts.items(), reverse=True)))
print('Offline binary/asset evidence verified. Runtime catalogue also filters summonSkill. Gameplay NOT tested.')
