# Yingtian Academy Catalog 1.0.0

Mod MelonLoader IL2CPP khusus **应天书院 / Yingtian Academy**, building ID 74, kota 应天 ID 67.

## Hasil mod

- Mengganti stok acak Academy dengan **satu buku untuk setiap jurus normal** dari database aktif: tier tertinggi ke terendah. Hidden/summon skill tidak dimasukkan; jurus ID 0 (吐纳法) valid dan ikut.
- Data game yang diperiksa: **1.043 jurus terlihat**, tier internal 5 → 0: **71 / 168 / 180 / 225 / 225 / 174**. Jumlah runtime dapat berbeda kalau database dimodifikasi mod lain.
- Termasuk jurus berbagai aliran; tidak dibatasi pool acak/faksi toko vanilla. Ini katalog lengkap, bukan hanya memperbaiki urutan 15 buku lama.
- Tier jurus berbeda dari kualitas salinan buku. Kualitas tetap memakai `RandomRareLvByBossLv` bawaan (bossLv toko Academy=1); tidak dipaksa kualitas tertinggi.
- Harga dibuat oleh `ItemData.SetBookData` → `CountValueAndWeight`. Jalur perdagangan/discount bawaan tidak dipatch. Tidak ada harga custom.
- Hanya stok Academy dan urutan daftar tampilan Academy yang diubah; toko lain, uang toko, uang pemain, inventaris pemain, difficulty, dan mod achievement tidak diubah.
- Tidak mengisi stok setiap kali toko dibuka. Pembelian tetap mengurangi stok sampai restock game berikutnya. Katalog yang dibeli/disimpan memakai objek buku vanilla.

## Kapan aktif / uji manual

DLL ada di `Mods/YingtianAcademyCatalog.dll`. **File terpasang tidak berarti sudah dimuat oleh proses game yang sedang berjalan.**

1. Pengguna sendiri menjalankan game pada sesi berikutnya melalui cara biasanya; agent tidak membuka/menutup/restart game.
2. Cari `[Yingtian Academy Catalog] READY` di `MelonLoader/Latest.log`. READY hanya berarti hook terpasang.
3. Save lama: tunggu **refresh bangunan bulanan berikutnya** setelah mod dimuat. Stok tersimpan tidak ditimpa hanya karena load save/buka toko. New Game: katalog dipasang saat generator toko native pertama berjalan.
4. Cari `STOCK: Academy catalogue=...` pada log, lalu buka menu manual Academy. Cari `DISPLAY: ... tier descending`.
5. Pastikan tier tertinggi tampil lebih dulu, beli satu buku, tutup/buka menu toko: buku yang dibeli tidak muncul lagi sebelum restock. Cek juga toko lain dan inventaris pemain tetap normal.
6. Harga transaksi dapat berbeda dari base value karena modifier perdagangan vanilla. Jangan samakan kualitas buku dengan tier jurus.

Log STOCK membuktikan callback generator berjalan; DISPLAY membuktikan daftar yang ditargetkan diurutkan. Keduanya bukan bukti transaksi berhasil. **Gameplay dan transaksi Steam/game belum diuji oleh agent.**

Katalog besar bisa menambah waktu restock/save dan beban UI; game memakai virtualized item list, tetapi performa 1.043 buku belum diukur dalam game. Aman jika mencoba pada salinan save yang dibuat pengguna sendiri.

## Cara kerja vanilla yang ditemukan

- `BuildingData` menetapkan `2000-15-1-3`: base uang 2000, base jumlah 15, bossLv 1, item type 3 (Book). Bukan jaminan 15 buku persis: jumlah dimodifikasi oleh level bangunan, keamanan area, dan RNG.
- Level input generator toko diturunkan dari **level bangunan, WorldData.TimeDifficulty, dan gameDifficulty**, lalu undian generator menentukan tier buku. Toko tidak otomatis menawarkan tier maksimum.
- Pada binary yang diperiksa, input level toko:
  `min(10, (TimeDifficulty*0.5 + buildingLv*0.5) * max(1, 1.25 - gameDifficulty*0.06))`.
- `GenerateShopItem` dapat memberi bonus level acak; `GenerateRandomItem` tipe Book mengonversi level itu menjadi skillLv melalui RNG; `GenerateBook` memilih jurus dari pool yang sesuai dan membatasi tier terhadap data tersedia.
- Base value buku memakai tier jurus (`ItemData.itemLv`) dan kualitas salinan (`ItemData.rareLv`): `500 * 2^itemLv * (1 + 0.2*rareLv)`, dikonversi ke integer oleh game. Contoh tier5 kualitas0: **16.000 base value**, belum modifier jual/beli.
- `GetItemPrice` tetap memakai jalur perdagangan native, termasuk trade/favor/area/treasure rate yang berlaku.

## Implementasi dan batas

- Prefix `GameController.GenerateShopItem`: cocokkan area67 + building74 + pointer inventaris toko; seleksi database, stage katalog, validasi harga native positif, baru swap list/index/weight. Uang/owner/capacity tidak ditimpa. Gagal sebelum commit → vanilla.
- Prefix `BuildingUIController.ShowBuildingShop`: hanya menandai inventaris untuk display; tidak membuat buku.
- Postfix `ItemListController.ResetSortType`: mengurutkan `currentDataList` khusus inventaris Academy sebelum native list refresh merender sel. ItemLv descending, subtype/skillID sebagai tie-breaker. Preferensi sort global pemain tidak ditulis. Sort pilihan lain di Academy tetap dioverride tier-desc sesuai tujuan mod.
- Tidak menambal GameAssembly.dll atau resources.assets; tidak mengedit save di disk. Uninstall menghentikan penggantian stok berikutnya; buku vanilla yang sudah tersimpan tidak otomatis dihapus.

## Build / tes offline

```bash
bash YingtianAcademyCatalog/build.sh --install
dotnet run --project YingtianAcademyCatalog/Tests/Tests.csproj -c Release
/tmp/longyin-achievement-inspect/bin/python YingtianAcademyCatalog/verify_native.py
```

Build: SDK .NET, target net6.0, referensi DLL MelonLoader + interop game lokal. Tests: net10.0; menjalankan source Catalog.cs dan Mod.cs dengan managed stand-ins, **bukan Harmony/IL2CPP live**. Python verifier membutuhkan `pefile capstone UnityPy`; path venv di atas adalah environment lokal saat mod dibuat. Script build tidak menjalankan game.

19 tes offline mencakup filtering, ID0 valid, urutan, scope exact, native quality delegation, stok/index/weight, uang/owner tetap, harga hilang→fallback, rollback commit, no-refill-on-open, UI pemain tidak berubah.

## Bukti reverse engineering (build saat ini)

GameAssembly SHA256: `ae5d88363f8a32de32a6d387fb2815bfe20f95036cde9578c564227858eca079`.

RVA (bukan patch offset yang ditulis mod):
- `MonthRefreshAllBuildings`: 0x18AC340 → `RefreshOneAreaBuildings`: 0x18B1B70 → `GenerateShopItem`: 0x188AB60.
- `GenerateRandomItem`: 0x1888DD0; `GenerateBook`: 0x187C350; `RandomRareLvByBossLv`: 0x18B1540.
- `ItemData.SetBookData`: 0xA23B60 → `CountValueAndWeight`: 0xA20080; book price branch 0xA203A4.
- `ItemIconController.GetItemPrice`: 0xA26090.
- `ShowBuildingShop`: 0x927350 → `ShowTradeUI`: 0x819690.
- `RefreshItemList`: 0xA2B8F0 → `ResetSortType`: 0xA2C1F0; virtualized `currentDataList`.

Sesudah update game, build/check ulang. Verifier menolak hash berbeda; mod memakai binding metode/field, bukan menulis alamat native tetap. Mod lain yang mengganti generator/sorting yang sama bisa konflik; kompatibilitas gameplay belum diuji.
