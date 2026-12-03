using LenteraDirah.Analytics;

namespace LenteraDirah.Economy
{
    public enum PurchaseResult
    {
        Success,
        InsufficientFunds,
        AlreadyOwned
    }

    /// <summary>Validasi pembelian: potong saldo, tambah inventori, kirim event.</summary>
    public static class ShopService
    {
        public static PurchaseResult Buy(ShopItemId id)
        {
            ShopItemDefinition item = ShopCatalog.Get(id);

            if (item.Permanent && Inventory.Owns(id))
            {
                return PurchaseResult.AlreadyOwned;
            }

            int balance = Wallet.Balance;

            if (balance < item.Price)
            {
                GameEvents.PurchaseFailed(item.EventId, item.Price, balance, "insufficient_funds");
                return PurchaseResult.InsufficientFunds;
            }

            Wallet.TrySpend(item.Price);
            Inventory.Grant(id, 1);
            GameEvents.ItemPurchased(item.EventId, item.Price, balance, Wallet.Balance, Inventory.Count(id));

            return PurchaseResult.Success;
        }
    }
}
