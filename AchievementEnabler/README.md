# Achievement Enabler 1.0.0

Mod MelonLoader terpisah untuk LongYinLiZhiZhuan (Unity IL2CPP / Windows).
Memungkinkan progres gameplay melewati penolakan `WorldData.cheated` pada
`GameDataController.ChangeAchStats(int, float)`. Bukan unlock-all.

## Pakai

1. DLL terpasang di `Mods/AchievementEnabler.dll`.
2. Save manual, keluar game normal, lalu buka lagi lewat Steam.
3. Cek `MelonLoader/Latest.log`: cari `[Achievement_Enabler]` dan
   `Active: ChangeAchStats cheat-flag gate bypass only`.
4. Main sampai memenuhi achievement yang belum dimiliki. Konfirmasi di Steam,
   bukan hanya notifikasi/log mod.

Mod tidak hot-load ke proses game yang sudah berjalan. Jangan paksa tutup game.
Ketika flag benar-benar dilewati, ada log sekali `Cheat-flag bypass used`.
Log itu hanya membuktikan callback dipakai, bukan Steam menerima achievement.

## Batas yang disengaja

- Relax mode dan syarat custom difficulty tetap mengikuti game asli.
- Threshold, ID, delta progres, koneksi dan validasi statistik Steam tidak diubah.
- Tidak mengirim unlock langsung, tidak membuat progres palsu atau replay event lama.
- Progres yang dulu dibuang game tidak bisa dipulihkan otomatis.
- `cheated` hanya diubah selama pemanggilan sinkron pencatatan progres, lalu
  dikembalikan melalui Harmony finalizer, termasuk ketika original melempar exception.
- Tidak menghapus flag secara permanen, tidak menyentuh `cheating`, tidak mematikan
  `CheatCheck`, tidak mengganti GameAssembly.dll atau mod lain.
- Belum dibuktikan bahwa MelonLoader sendiri menandai save sebagai cheated.
  Jika flag tidak aktif, patch ini tidak mengubah hasil.

## Disable / rollback

Tutup game lalu jalankan dari folder game:

```bash
mv Mods/AchievementEnabler.dll AchievementEnabler/AchievementEnabler.disabled.dll
```

Atau sesudah first launch, ubah hanya `Enabled = false` pada bagian
`[AchievementEnabler]` di `UserData/MelonPreferences.cfg`, lalu restart game.
Tidak ada pengaturan mod lama yang diganti oleh installer ini.
Achievement yang sudah diberikan Steam tidak dihapus oleh uninstall.

## Build / tests

```bash
bash AchievementEnabler/build.sh
dotnet run --project AchievementEnabler/Tests/Tests.csproj -c Release
bash AchievementEnabler/build.sh --install
```

Build memakai .NET SDK dan referensi MelonLoader + interop assemblies lokal,
target net6.0. Tests memakai net10.0 dan test doubles, mengompilasi source mod
yang sama; bukan pengujian native Harmony, IL2CPP atau koneksi Steam.
Installer membackup DLL lama sebelum overwrite.

## Bukti reverse engineering

GameAssembly.dll SHA256 saat inspeksi:
`ae5d88363f8a32de32a6d387fb2815bfe20f95036cde9578c564227858eca079`

Alamat di bawah adalah RVA build ini, bukan offset yang ditulis mod:

- `ChangeAchStats`: RVA `0xBB5570`, panjang `0x486`.
- `0xBB5665`: baca `worldData + 0xA4` (`relaxMode`), return jika true.
- `0xBB56A8`: pengecekan static platform/build flag; salah satu jalur melewati
  pemeriksaan cheated. Tidak diubah oleh mod.
- `0xBB5731`: baca `worldData + 0x99` (`cheated`), return jika true.
- `0xBB57CF`: call `CustomDifficultyData.CanUnlockAchievement`, return jika false.
- `CanUnlockAchievement` RVA `0x653570` membandingkan hasil helper dengan 2;
  ini gate difficulty, bukan deteksi mod, jadi tidak dipatch.
- `CheckAch` RVA `0xBB5A00` memeriksa SteamStatsReady dan threshold asli sebelum
  memanggil `UnlockAchievement` RVA `0xBC9770`.
- Steam endpoint RVA `0xA17710` tetap dikelola game asli.

Signature dan field dipastikan dari Cpp2IL dummy DLL + interop DLL; cabang
dipastikan lewat disassembly native (pefile + Capstone). Dummy method bodies
bukan source logika game.

## Status verifikasi

Game sedang berjalan saat pemasangan; tidak direstart otomatis untuk menjaga
progress pengguna. Build, managed tests dan kecocokan DLL dapat diuji offline.
Pemuatan patch native dan unlock Steam nyata memerlukan restart dan gameplay.
Jangan menganggap build sukses sebagai bukti achievement sudah berhasil.
