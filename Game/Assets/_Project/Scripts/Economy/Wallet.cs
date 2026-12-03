using LenteraDirah.Analytics;
using UnityEngine;

namespace LenteraDirah.Economy
{
    /// <summary>Saldo Kepeng yang disimpan di PlayerPrefs.</summary>
    public static class Wallet
    {
        public const string BalanceKey = "ld_kepeng";
        public const int StarterBalance = 50;

        private const string StarterFlagKey = "ld_kepeng_initialized";

        public static int Balance => Mathf.Max(0, PlayerPrefs.GetInt(BalanceKey, 0));

        /// <summary>Memberi modal awal sekali untuk instalasi baru dan mencatatnya sebagai event.</summary>
        public static void EnsureInitialized()
        {
            if (PlayerPrefs.GetInt(StarterFlagKey, 0) == 1)
            {
                return;
            }

            PlayerPrefs.SetInt(StarterFlagKey, 1);
            PlayerPrefs.SetInt(BalanceKey, StarterBalance);
            PlayerPrefs.Save();
            GameEvents.KepengEarned("initial", StarterBalance, StarterBalance, 0);
        }

        public static bool TrySpend(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            int balance = Balance;

            if (balance < amount)
            {
                return false;
            }

            Set(balance - amount);
            return true;
        }

        public static void Add(int amount, string source, int levelNumber)
        {
            if (amount <= 0)
            {
                return;
            }

            int balance = Balance + amount;
            Set(balance);
            GameEvents.KepengEarned(source, amount, balance, levelNumber);
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(BalanceKey);
            PlayerPrefs.DeleteKey(StarterFlagKey);
        }

        private static void Set(int value)
        {
            PlayerPrefs.SetInt(BalanceKey, Mathf.Max(0, value));
            PlayerPrefs.Save();
        }
    }
}
