using LenteraDirah.Analytics;
using UnityEngine;

namespace LenteraDirah.Economy
{
    public sealed class DailyReward
    {
        public int DayNumber;
        public int Streak;
        public int Kepeng;
        public ShopItemId? Item;
        public int ItemQuantity;
        public string Label;

        public string EventItem => Item.HasValue ? ShopCatalog.Get(Item.Value).EventId : "kepeng";
        public int EventAmount => Item.HasValue ? ItemQuantity : Kepeng;
    }

    /// <summary>
    /// Login harian dengan siklus 5 hari bergaya Panca Wara (Umanis, Paing, Pon, Wage, Kliwon).
    /// Ini siklus hadiah yang distilir, bukan perhitungan kalender Pawukon sebenarnya.
    /// </summary>
    public static class DailyRewardService
    {
        public const string LastClaimKey = "ld_last_claim_utc";
        public const string StreakKey = "ld_claim_streak";
        public const int CycleLength = 5;

        private const string DateFormat = "yyyy-MM-dd";

        private static readonly string[] CycleNames = { "UMANIS", "PAING", "PON", "WAGE", "KLIWON" };

        public static string CycleName(int dayNumber)
        {
            int index = Mathf.Clamp(dayNumber - 1, 0, CycleLength - 1);
            return CycleNames[index];
        }

        /// <summary>
        /// True bila hari ini belum diklaim. Tidak mengubah PlayerPrefs.
        /// </summary>
        public static bool TryGetPending(out int dayNumber, out int streak, out int daysSinceLast, out bool isFirstEver)
        {
            string stored = PlayerPrefs.GetString(LastClaimKey, string.Empty);
            string today = Today();
            int previousStreak = Mathf.Max(0, PlayerPrefs.GetInt(StreakKey, 0));

            isFirstEver = string.IsNullOrEmpty(stored);
            daysSinceLast = 0;
            streak = 1;
            dayNumber = 1;

            if (isFirstEver)
            {
                return true;
            }

            if (!System.DateTime.TryParseExact(stored, DateFormat, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out System.DateTime lastClaim))
            {
                isFirstEver = true;
                return true;
            }

            daysSinceLast = Mathf.Max(0, System.DateTime.UtcNow.Date.Subtract(lastClaim.Date).Days);

            if (daysSinceLast == 0 || string.Equals(stored, today, System.StringComparison.Ordinal))
            {
                return false;
            }

            streak = daysSinceLast == 1 ? previousStreak + 1 : 1;
            dayNumber = ((streak - 1) % CycleLength) + 1;
            return true;
        }

        public static DailyReward Claim()
        {
            if (!TryGetPending(out int dayNumber, out int streak, out _, out _))
            {
                return null;
            }

            DailyReward reward = Build(dayNumber, streak);

            PlayerPrefs.SetString(LastClaimKey, Today());
            PlayerPrefs.SetInt(StreakKey, streak);
            PlayerPrefs.Save();

            if (reward.Kepeng > 0)
            {
                Wallet.Add(reward.Kepeng, "daily_login", 0);
            }

            if (reward.Item.HasValue)
            {
                Inventory.Grant(reward.Item.Value, reward.ItemQuantity);
            }

            GameEvents.DailyRewardClaimed(dayNumber, streak, reward.EventItem, reward.EventAmount, Wallet.Balance);

            return reward;
        }

        public static DailyReward Build(int dayNumber, int streak)
        {
            DailyReward reward = new DailyReward { DayNumber = dayNumber, Streak = streak };

            switch (dayNumber)
            {
                case 1:
                    reward.Kepeng = 30;
                    break;
                case 2:
                    reward.Kepeng = 50;
                    break;
                case 3:
                    reward.Item = ShopItemId.Oil;
                    reward.ItemQuantity = 1;
                    break;
                case 4:
                    reward.Kepeng = 80;
                    break;
                default:
                    reward.Item = ShopItemId.Dupa;
                    reward.ItemQuantity = 1;
                    reward.Kepeng = 50;
                    break;
            }

            reward.Label = Describe(reward);
            return reward;
        }

        public static string PendingSummary(out int dayNumber, out int streak)
        {
            if (!TryGetPending(out dayNumber, out streak, out _, out _))
            {
                return string.Empty;
            }

            return $"Hari ke-{dayNumber} — {CycleName(dayNumber)}";
        }

        /// <summary>Untuk demo: memundurkan tanggal klaim agar hadiah hari berikutnya bisa direkam hari ini.</summary>
        public static void AdvanceDay()
        {
            string stored = PlayerPrefs.GetString(LastClaimKey, string.Empty);

            if (string.IsNullOrEmpty(stored))
            {
                PlayerPrefs.SetString(LastClaimKey, System.DateTime.UtcNow.Date.AddDays(-1).ToString(DateFormat,
                    System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                PlayerPrefs.SetString(LastClaimKey, System.DateTime.UtcNow.Date.AddDays(-1).ToString(DateFormat,
                    System.Globalization.CultureInfo.InvariantCulture));
            }

            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(LastClaimKey);
            PlayerPrefs.DeleteKey(StreakKey);
            PlayerPrefs.Save();
        }

        private static string Describe(DailyReward reward)
        {
            if (reward.Item.HasValue)
            {
                string itemName = ShopCatalog.Get(reward.Item.Value).Name;
                string amount = reward.ItemQuantity > 1 ? $" x{reward.ItemQuantity}" : string.Empty;
                string extra = reward.Kepeng > 0 ? $" + {reward.Kepeng} KEPENG" : string.Empty;
                return $"{itemName}{amount}{extra}";
            }

            return $"{reward.Kepeng} KEPENG";
        }

        private static string Today()
        {
            return System.DateTime.UtcNow.ToString(DateFormat, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
