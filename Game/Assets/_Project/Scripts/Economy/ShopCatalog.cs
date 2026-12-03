namespace LenteraDirah.Economy
{
    public enum ShopItemId
    {
        Oil = 0,
        Dupa = 1,
        Tirta = 2,
        Usada = 3,
        Cahaya = 4
    }

    public sealed class ShopItemDefinition
    {
        public ShopItemDefinition(ShopItemId id, string eventId, string prefsKey, string name, string description, int price, bool permanent)
        {
            Id = id;
            EventId = eventId;
            PrefsKey = prefsKey;
            Name = name;
            Description = description;
            Price = price;
            Permanent = permanent;
        }

        public ShopItemId Id { get; }
        public string EventId { get; }
        public string PrefsKey { get; }
        public string Name { get; }
        public string Description { get; }
        public int Price { get; }
        public bool Permanent { get; }
    }

    /// <summary>Harga dan efek item Warung Mpu Bharada.</summary>
    public static class ShopCatalog
    {
        public static readonly ShopItemDefinition[] Items =
        {
            new ShopItemDefinition(ShopItemId.Oil, "oil", "ld_inv_oil", "MINYAK OBOR", "Isi ulang lentera +35% energi. Tekan Q di dalam level.", 25, false),
            new ShopItemDefinition(ShopItemId.Dupa, "dupa", "ld_inv_dupa", "DUPA HARUM", "Tenangkan semua Bayangan Wabah dalam radius 5. Tekan X.", 40, false),
            new ShopItemDefinition(ShopItemId.Tirta, "tirta", "ld_inv_tirta", "TIRTA AMERTA", "Pulihkan 1 nyawa saat game over. Sekali pakai.", 60, false),
            new ShopItemDefinition(ShopItemId.Usada, "usada", "ld_upgrade_usada", "LENTERA USADA", "Permanen: energi lentera menyusut 20% lebih lambat.", 120, true),
            new ShopItemDefinition(ShopItemId.Cahaya, "cahaya", "ld_cosmetic_cahaya", "CAHAYA EMAS", "Permanen: pancaran lentera berwarna keemasan.", 40, true)
        };

        public static ShopItemDefinition Get(ShopItemId id)
        {
            return Items[(int)id];
        }
    }
}
