"""Read-only evidence checks for the exact installed native game build.
Requires pefile and capstone; does not launch or modify the game.
"""
import hashlib
import struct
from pathlib import Path
import capstone
import pefile

root = Path(__file__).resolve().parent.parent
binary = root / 'GameAssembly.dll'
expected = 'ae5d88363f8a32de32a6d387fb2815bfe20f95036cde9578c564227858eca079'
assert hashlib.sha256(binary.read_bytes()).hexdigest() == expected, 'Game build changed: re-inspect before trusting RVAs'
pe = pefile.PE(str(binary))
decoder = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
checks = 1

def check_call(rva, target):
    global checks
    raw = pe.get_data(rva, 5)
    assert raw[0] == 0xE8 and rva + 5 + struct.unpack('<i', raw[1:])[0] == target, hex(rva)
    checks += 1

for caller in (0x2B0E73, 0x18868AD, 0x1880B56, 0x18BA1FE):
    check_call(caller, 0x6546B0)

# Native callers add 1 to additive difficulty rate before multiplication.
one = struct.unpack('<f', pe.get_data(0x18D6AE4, 4))[0]
assert one == 1.0
checks += 1
for rva, mnemonic in ((0x2B0E82, 'addss'), (0x2B0ECB, 'mulss'),
                      (0x18868B9, 'addss'), (0x1886920, 'mulss'),
                      (0x1880B6A, 'addss'), (0x1880B8E, 'mulss')):
    insn = next(decoder.disasm(pe.get_data(rva, 15), rva))
    assert insn.mnemonic == mnemonic, (hex(rva), insn.mnemonic)
    checks += 1

# Native enum dispatch for strength=5 / number=6 points to level * rate paths.
for enum, branch in ((5, 0x6547CB), (6, 0x6547E6)):
    assert struct.unpack('<I', pe.get_data(0x654864 + enum * 4, 4))[0] == branch
    checks += 1
assert abs(struct.unpack('<f', pe.get_data(0x18D6AA8, 4))[0] - 0.2) < 1e-6
checks += 1
print(f'{checks}/{checks} static native evidence checks passed; runtime/gameplay not executed.')
