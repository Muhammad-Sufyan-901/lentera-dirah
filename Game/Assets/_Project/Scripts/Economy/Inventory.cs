using UnityEngine;

namespace LenteraDirah.Economy
{
    /// <summary>Stok consumable dan status item permanen, disimpan di PlayerPrefs.</summary>
    public static class Inventory
    {
        public const float UsadaDecayMultiplier = 0.8f;

        public static int Count(ShopItemId id)
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(ShopCatalog.Get(id).PrefsKey, 0));
        }

        public static bool Owns(ShopItemId id)
        {
            return Count(id) > 0;
        }

        public static void Grant(ShopItemId id, int quantity)
        {
            if (quantity <= 0)
            {
                return;
            }

            ShopItemDefinition item = ShopCatalog.Get(id);
            int current = Count(id);
            PlayerPrefs.SetInt(item.PrefsKey, item.Permanent ? 1 : current + quantity);
            PlayerPrefs.Save();
        }

        public static bool TryConsume(ShopItemId id)
        {
            ShopItemDefinition item = ShopCatalog.Get(id);

            if (item.Permanent)
            {
                return false;
            }

            int current = Count(id);

            if (current <= 0)
            {
                return false;
            }

            PlayerPrefs.SetInt(item.PrefsKey, current - 1);
            PlayerPrefs.Save();
            return true;
        }

        public static float EnergyDecayMultiplier => Owns(ShopItemId.Usada) ? UsadaDecayMultiplier : 1f;

        public static bool GoldenLantern => Owns(ShopItemId.Cahaya);

        public static string Summary()
        {
            return $"Minyak {Count(ShopItemId.Oil)} · Dupa {Count(ShopItemId.Dupa)} · Tirta {Count(ShopItemId.Tirta)}";
        }

        public static void Reset()
        {
            foreach (ShopItemDefinition item in ShopCatalog.Items)
            {
                PlayerPrefs.DeleteKey(item.PrefsKey);
            }

            PlayerPrefs.Save();
        }
    }
}
