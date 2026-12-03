# Event Tracking — Lentera Dirah (Unity Analytics)

Praktikum 1, Pertemuan 8 — event tracking berbasis **fitur**, bukan instrumentasi harfiah:
sistem **login harian (Puja Harian)** dan **pembelian item (Warung Mpu Bharada)** dengan mata uang **Kepeng**.

Kode: `Game/Assets/_Project/Scripts/Economy/` dan `Scripts/Analytics/`.
Tracker aktif otomatis lewat `[RuntimeInitializeOnLoadMethod]` — tidak ada objek scene yang perlu dirakit.
Overlay **F9** disertakan di semua build (termasuk rilis), jadi satu build cukup untuk bermain sekaligus merekam demo.

## 1. Desain fitur

### Mata uang Kepeng
| Sumber | Jumlah |
|---|---|
| Modal awal (instalasi baru) | 50 |
| Menyelesaikan level | `Round(skorLevel / 40)` ≈ 47–50 |
| Bonus clear pertama tiap level | +25 |
| Klaim Puja Harian | 30–80 |

### Warung Mpu Bharada (item purchasing)
| Item | Harga | Jenis | Efek |
|---|---|---|---|
| Minyak Obor | 25 | consumable | `Q` → +35% energi lentera |
| Dupa Harum | 40 | consumable | `X` → stun semua Bayangan Wabah radius 5 selama 3 dtk |
| Tirta Amerta | 60 | consumable | tombol di layar Game Over → kembali bermain dengan 1 nyawa |
| Lentera Usada | 120 | permanen | penyusutan energi −20% |
| Cahaya Emas | 40 | permanen (kosmetik) | warna pancaran lentera menjadi keemasan |

Catatan: kosmetik memakai **warna lentera**, bukan udeng, karena sprite Bahula satu lapis
(`SpriteRenderer` tunggal) sehingga udeng tidak bisa diwarnai terpisah.

### Puja Harian (daily login) — siklus 5 hari Panca Wara
| Hari | Nama | Hadiah |
|---|---|---|
| 1 | Umanis | 30 Kepeng |
| 2 | Paing | 50 Kepeng |
| 3 | Pon | 1 Minyak Obor |
| 4 | Wage | 80 Kepeng |
| 5 | Kliwon | 1 Dupa Harum + 50 Kepeng |

Modal muncul otomatis sekali per hari UTC di menu utama, tombol **KLAIM HADIAH** atau **NANTI**.
Bolong satu hari → rentetan kembali ke hari 1. Siklus ini **distilir** dari lima nama hari Bali,
bukan perhitungan Pawukon 210 hari.

Penyimpanan: `ld_kepeng`, `ld_inv_*`, `ld_upgrade_usada`, `ld_cosmetic_cahaya`,
`ld_last_claim_utc`, `ld_claim_streak`, `ld_cleared_level_1..3`.

## 2. Skema event (buat di Dashboard sebelum Play)

Unity Analytics **menolak event tanpa skema**. Buat 9 event di
**cloud.unity.com → Development → Products → Analytics → Event Manager → Add New → Custom Event**,
lalu tambahkan parameter dengan nama dan tipe yang sama persis (case sensitive).

Parameter `level`, `id`, `name`, `timestamp`, `value`, `time`, `source` termasuk **reserved** —
karena itu dipakai `level_number`, `item_id`, `reason`, dst.

### game_launch
| Parameter | Tipe |
|---|---|
| platform | string |
| app_version | string |
| session_id | string |

### daily_login
| Parameter | Tipe | Keterangan |
|---|---|---|
| streak_days | int | login berturut-turut |
| days_since_last | int | 0 bila hari yang sama, ≥1 saat hari baru |
| is_first_ever | bool | instalasi pertama |

### daily_reward_claimed
| Parameter | Tipe | Keterangan |
|---|---|---|
| day_number | int | 1–5 (posisi siklus) |
| streak_days | int | rentetan hari |
| reward_item | string | `kepeng` / `oil` / `dupa` |
| reward_amount | int | jumlah Kepeng atau jumlah item |
| currency_after | int | saldo Kepeng setelah klaim |

### kepeng_earned
| Parameter | Tipe | Keterangan |
|---|---|---|
| source | string | `initial` / `daily_login` / `level_clear` / `level_first_clear` |
| amount | int | |
| balance | int | saldo setelah penambahan |
| level_number | int | 0 bila tidak terkait level |

### shop_opened
| Parameter | Tipe | Keterangan |
|---|---|---|
| source | string | `main_menu` / `victory` |
| currency_balance | int | saldo saat panel dibuka |

### item_purchased
| Parameter | Tipe | Keterangan |
|---|---|---|
| item_id | string | `oil`, `dupa`, `tirta`, `usada`, `cahaya` |
| price | int | |
| currency_before | int | |
| currency_after | int | |
| owned_count | int | stok/pemilikan setelah transaksi |

### purchase_failed
| Parameter | Tipe | Keterangan |
|---|---|---|
| item_id | string | |
| price | int | |
| currency_balance | int | saldo saat gagal |
| reason | string | `insufficient_funds` |

### item_used
| Parameter | Tipe | Keterangan |
|---|---|---|
| item_id | string | `oil` / `dupa` / `tirta` |
| level_number | int | |
| context | string | `hotkey` / `revive` |

### session_end
| Parameter | Tipe |
|---|---|
| session_seconds | float |
| event_count | int |

## 3. Titik pemicu di kode

| Event | Sumber |
|---|---|
| `game_launch`, `daily_login`, `session_end` | `AnalyticsTracker` |
| `kepeng_earned` | `Wallet.Add` / `Wallet.EnsureInitialized` |
| `daily_reward_claimed` | `DailyRewardService.Claim` |
| `shop_opened` | `UIManager.OpenShop` |
| `item_purchased`, `purchase_failed` | `ShopService.Buy` |
| `item_used` | `PlayerController.TryUseOil/TryUseDupa`, `GameManager.ReviveWithTirta` |

## 4. Alur verifikasi

1. `Tools → Lentera Dirah → 4. Diagnostik Analytics` — cek project ID, paket, saldo Kepeng, inventori.
2. Play → modal **PUJA HARIAN** muncul; overlay **F9** menunjukkan `daily_login` + `kepeng_earned (initial)`.
3. Klik **KLAIM HADIAH** → `daily_reward_claimed` + `kepeng_earned (daily_login)`.
4. **WARUNG** → `shop_opened`; beli Minyak (25) → `item_purchased`; coba Lentera Usada saat saldo kurang →
   `purchase_failed`.
5. Masuk level, tekan `Q` → `item_used` (oil); selesaikan level → `kepeng_earned (level_first_clear)`.
6. Dashboard → **Event Browser** (5–15 menit) → **Game Performance / Data Explorer** (±1 jam).

## 5. Alat demo (menu editor)

| Menu | Fungsi |
|---|---|
| `4. Diagnostik Analytics` | cek tautan Services + cetak saldo/inventori |
| `5. Reset Upgrade & Kepeng` | kembali ke modal 50 Kepeng |
| `6. Reset Login Harian` | Puja Harian kembali ke hari 1 |
| `7. Majukan Hari Login` | memundurkan tanggal klaim untuk merekam hari 2–5 hari ini |
| `8. Buka Dashboard Analytics` | buka cloud.unity.com |

## 6. Troubleshooting

| Gejala | Penyebab | Solusi |
|---|---|---|
| Overlay `UGS OFFLINE` | Project belum ditautkan / tanpa internet | Services → Create/Use project, lalu Play lagi |
| `UGS READY` tapi dashboard kosong | Skema belum dibuat / nama parameter beda | Buat 9 skema sesuai tabel di atas |
| Event di tab *Invalid Events* | Tipe parameter tidak cocok (int vs string) | Samakan tipe di Event Manager |
| `daily_login` tidak muncul saat demo ulang | Sudah diklaim hari ini (UTC) | `Tools → … → 7. Majukan Hari Login` |
| Tombol KLAIM tidak berefek | Hadiah hari ini sudah diklaim | Modal tidak akan muncul lagi sampai hari berikutnya |
| Barang terbeli tapi tidak terpakai saat Play | Stok consumable habis | Beli lagi; stok terlihat di baris Warung |

## 7. Skenario rekaman demo (60–90 detik)

| Detik | Aksi |
|---|---|
| 0–10 | Buka `LenteraDirah.app`; modal **PUJA HARIAN** hari ke-1, overlay F9 |
| 10–20 | Klik **KLAIM HADIAH** → saldo 50 → 80, event `daily_reward_claimed` |
| 20–40 | Buka **WARUNG**: beli **Minyak Obor** (80 → 55), coba **Lentera Usada** → `purchase_failed` |
| 40–55 | **MULAI BERMAIN** → NORMAL → `Q` memakai minyak (`item_used`) |
| 55–75 | Selesaikan level 1 → `kepeng_earned` (skor/40 + bonus clear pertama), tunjukkan saldo baru |
| 75–90 | Alt-Tab ke dashboard: **Event Browser** menampilkan event yang sama |
