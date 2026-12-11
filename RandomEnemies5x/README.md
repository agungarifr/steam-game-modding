# Random Enemies 5x — 1.0.0

Mod MelonLoader/net6.0 untuk game Windows IL2CPP ini. Mengganti **ujung kanan**
dua slider custom difficulty dari +100% (2x) menjadi **+400% (5x baseline)**:

- Random enemy strength
- Number of random enemies

Ini bukan 5x dari 2x (=10x). Slider lain dan posisi selain paling kanan tetap asli.

## Mulai game baru

1. Save progress yang ingin disimpan, keluar game normal, buka lagi melalui Steam.
2. Di Custom options, geser **kedua slider enemy sampai paling kanan** seperti
   screenshot awal. Keduanya sekarang menampilkan `+400% (5x)`.
3. Baru Start New Game. Jangan start sebelum restart: DLL baru tidak hot-load.
4. Setelah dunia/encounter dibuat, cek `MelonLoader/Latest.log`:

```bash
grep -E 'Random_Enemies_5x|Random Enemies 5x|DISABLED' MelonLoader/Latest.log | tail -30
```

`READY` berarti native getter self-test pada object sementara berhasil.
`GAMEPLAY GenerateRandomEnemy ... number5xReads=...` membuktikan generator
memanggil rate patch. `GAMEPLAY GenerateHeroData ... strength5xReads=...`
membuktikan jalur pembuatan musuh membaca strength 5x.
`GAMEPLAY GetRandomEnemyNum ... finalEnemyCount=N` mencatat jumlah hasil encounter.
Hanya baris `completed` yang menandakan original method selesai normal.
Tidak ada baris GAMEPLAY berarti konsumsi runtime belum terbukti, bukan otomatis sukses.
Log dibatasi 12 baris per metode agar tidak spam; multiplier tidak dibatasi.

## Cara kerja / cakupan

- Harmony prefix `CustomDifficultyData.GetDifficultyRate(CustomDifficultyType)`: hanya
  enum `randomEnemyStrength=5` / `randomEnemyNum=6` dan level tersimpan `5`.
- Mengembalikan **4.0 additive rate**, karena native game memakai `1 + rate`.
- Bukan perubahan tulisan saja: native generator dunia, ukuran encounter,
  pembuatan hero random dan upgrade skill memakai getter yang sama.
- UI postfix membuat label kedua setting konsisten +400% (5x).
- Tidak menulis dictionary difficulty, tidak menaikkan level tersimpan ke 20,
  tidak mengubah skor difficulty/max talent, save file, atau mod lain.
- AchievementEnabler tetap terpisah; mod ini tidak melakukan unlock achievement.
- Berlaku juga untuk spawn baru pada save lama yang kedua slider-nya sudah level 5.
  Musuh lama yang telah terbentuk tidak ditulis ulang. Karena itu new game paling bersih.
- 5x adalah **multiplier input formula difficulty**, bukan jaminan tiap atribut
  final atau jumlah setiap encounter persis 5x: RNG, pembulatan, batas spawn,
  minimum/maksimum dan formula stat game masih berlaku.
- Musuh cerita/fixed encounter yang tidak memakai setting random enemy tetap asli.
- Banyak musuh dapat memperberat loading, RAM dan FPS.

## Bukti native build ini

SHA256 GameAssembly.dll:
`ae5d88363f8a32de32a6d387fb2815bfe20f95036cde9578c564227858eca079`

RVA hasil pemetaan Cpp2IL + disassembly (bukan offset yang dipatch langsung):

- `GetDifficultyRate`: `0x6546B0`, positive level dikali `0.2`; level 5 = +1 asli.
- `PlotController.GetRandomEnemyNum`: `0x2B0C80`; call getter enum 6 di
  `0x2B0E73`, add 1 di `0x2B0E82`, multiply sebelum rounding di `0x2B0ECB`.
- `GameController.GenerateRandomEnemy`: `0x18866A0`; call enum 6 di
  `0x18868AD`, add 1 di `0x18868B9`, multiply di `0x1886920`.
- `GameController.GenerateHeroData`: `0x18805C0`; call enum 5 di
  `0x1880B56`, add 1 di `0x1880B6A`, multiply di `0x1880B8E`.
- `GameController.UpgradeSkill`: `0x18B9EE0`; call enum 5 di `0x18BA1FE`.
- Satu consumer enum 6 tambahan ditemukan pada callsite `0x692977`;
  getter patch otomatis berlaku padanya, tanpa klaim nama fungsi yang belum dipetakan.

`verify_native.py` memeriksa hash, callsites, aritmetika dan dispatch pada file asli,
read-only. Ini bukti statis, bukan pengganti tes gameplay.

## Build, test, install

```bash
bash RandomEnemies5x/build.sh
dotnet run --project RandomEnemies5x/Tests/Tests.csproj -c Release
# Python environment dengan pefile + capstone:
python3 RandomEnemies5x/verify_native.py
bash RandomEnemies5x/build.sh --install
```

Tests memakai source prefix/postfix asli dengan test doubles, net10.0. Tidak
memuat native game/Steam. Build DLL memakai referensi MelonLoader/interop lokal.
Jika install ulang, DLL lama dicadangkan di `RandomEnemies5x/backups/`.

## Rollback

Tutup game lalu jalankan dari folder game:

```bash
mv Mods/RandomEnemies5x.dll RandomEnemies5x/RandomEnemies5x.disabled.dll
```

Sesudah restart, ujung kanan kembali +100%/2x untuk perhitungan berikutnya.
Stat musuh yang sudah dibuat/disimpan dengan mod tidak otomatis dikurangi.

## Status runtime saat pengerjaan

Game yang lama masih berjalan dan izin kontrol layar (Accessibility, Event Posting,
Screen Recording) belum tersedia. Tidak ada restart paksa / new game otomatis.
Runtime self-test dan GAMEPLAY logs baru bisa diperiksa setelah restart pengguna.
