using System;
using LenteraDirah.Economy;
using UnityEditor;
using UnityEngine;

namespace LenteraDirah.Editor
{
    /// <summary>Pemeriksaan cepat kesiapan Unity Analytics dan alat bantu demo ekonomi.</summary>
    public static class AnalyticsDiagnostics
    {
        private const string DashboardUrl = "https://cloud.unity.com/analytics";

        [MenuItem("Tools/Lentera Dirah/4. Diagnostik Analytics", priority = 5)]
        public static void Report()
        {
            bool linked = !string.IsNullOrEmpty(CloudProjectSettings.projectId);
            bool packageInstalled = Type.GetType("Unity.Services.Analytics.AnalyticsService, Unity.Services.Analytics") != null;

            Debug.Log(
                "[Analytics] === Diagnostik ===\n" +
                $"Organisasi : {(string.IsNullOrEmpty(CloudProjectSettings.organizationName) ? "(belum ditautkan)" : CloudProjectSettings.organizationName)}\n" +
                $"Project ID : {(linked ? CloudProjectSettings.projectId : "(kosong — Services belum ditautkan)")}\n" +
                $"Paket SDK  : {(packageInstalled ? "terpasang" : "TIDAK terpasang")}\n" +
                $"Editor     : {Application.unityVersion}\n" +
                $"Kepeng     : {Wallet.Balance} · {Inventory.Summary()}\n" +
                "Langkah bila belum taut:\n" +
                "  1. Edit > Project Settings > Services > Create/Use project (login akun Unity).\n" +
                "  2. Buka https://cloud.unity.com > Development > Analytics > aktifkan.\n" +
                "  3. Event Manager: buat 9 event sesuai docs/analytics/EVENT_SCHEMA.md beserta parameternya.\n" +
                "  4. Play, lalu cek Event Browser (5-15 menit) dan Analytics > Game Performance.");

            if (!linked)
            {
                Debug.LogWarning("[Analytics] Project belum ditautkan: SDK gagal inisialisasi dan event hanya tersimpan lokal (overlay F9).");
            }
        }

        [MenuItem("Tools/Lentera Dirah/5. Reset Upgrade & Kepeng", priority = 6)]
        public static void ResetEconomy()
        {
            Wallet.Reset();
            Inventory.Reset();

            for (int level = 1; level <= 3; level++)
            {
                PlayerPrefs.DeleteKey($"ld_cleared_level_{level}");
            }

            PlayerPrefs.Save();
            Debug.Log("[Ekonomi] Kepeng, inventori, dan bonus clear pertama dihapus. Modal 50 Kepeng diberikan lagi saat Play.");
        }

        [MenuItem("Tools/Lentera Dirah/6. Reset Login Harian (demo ulang)", priority = 7)]
        public static void ResetDailyLogin()
        {
            DailyRewardService.Reset();
            Debug.Log("[Ekonomi] Riwayat klaim dihapus: Puja Harian kembali ke hari ke-1.");
        }

        [MenuItem("Tools/Lentera Dirah/7. Majukan Hari Login (demo hari berikutnya)", priority = 8)]
        public static void AdvanceLoginDay()
        {
            DailyRewardService.AdvanceDay();

            if (DailyRewardService.TryGetPending(out int day, out int streak, out _, out _))
            {
                Debug.Log($"[Ekonomi] Tanggal klaim dimundurkan. Hadiah berikutnya: hari ke-{day} ({DailyRewardService.CycleName(day)}), rentetan {streak}.");
            }
            else
            {
                Debug.LogWarning("[Ekonomi] Masih ada hadiah hari ini yang belum diklaim.");
            }
        }

        [MenuItem("Tools/Lentera Dirah/8. Buka Dashboard Analytics", priority = 9)]
        public static void OpenDashboard()
        {
            Application.OpenURL(DashboardUrl);
        }
    }
}
