using Unity.Services.Analytics;

namespace LenteraDirah.Analytics
{
    // Setiap kelas harus punya padanan skema di Unity Dashboard > Event Manager
    // (nama event + nama parameter + tipe). Lihat docs/analytics/EVENT_SCHEMA.md.
    // Fokus event: retensi harian (daily login/reward) dan ekonomi (Kepeng, Warung).
    // Nama parameter menghindari reserved word Unity Analytics (level, id, name, timestamp, ...).

    public sealed class GameLaunchEvent : Event
    {
        public GameLaunchEvent() : base("game_launch") { }

        public string Platform { set { SetParameter("platform", value); } }
        public string AppVersion { set { SetParameter("app_version", value); } }
        public string SessionId { set { SetParameter("session_id", value); } }
    }

    public sealed class DailyLoginEvent : Event
    {
        public DailyLoginEvent() : base("daily_login") { }

        public int StreakDays { set { SetParameter("streak_days", value); } }
        public int DaysSinceLast { set { SetParameter("days_since_last", value); } }
        public bool IsFirstEver { set { SetParameter("is_first_ever", value); } }
    }

    public sealed class DailyRewardClaimedEvent : Event
    {
        public DailyRewardClaimedEvent() : base("daily_reward_claimed") { }

        public int DayNumber { set { SetParameter("day_number", value); } }
        public int StreakDays { set { SetParameter("streak_days", value); } }
        public string RewardItem { set { SetParameter("reward_item", value); } }
        public int RewardAmount { set { SetParameter("reward_amount", value); } }
        public int CurrencyAfter { set { SetParameter("currency_after", value); } }
    }

    public sealed class KepengEarnedEvent : Event
    {
        public KepengEarnedEvent() : base("kepeng_earned") { }

        public string Source { set { SetParameter("source", value); } }
        public int Amount { set { SetParameter("amount", value); } }
        public int Balance { set { SetParameter("balance", value); } }
        public int LevelNumber { set { SetParameter("level_number", value); } }
    }

    public sealed class ShopOpenedEvent : Event
    {
        public ShopOpenedEvent() : base("shop_opened") { }

        public string Source { set { SetParameter("source", value); } }
        public int CurrencyBalance { set { SetParameter("currency_balance", value); } }
    }

    public sealed class ItemPurchasedEvent : Event
    {
        public ItemPurchasedEvent() : base("item_purchased") { }

        public string ItemId { set { SetParameter("item_id", value); } }
        public int Price { set { SetParameter("price", value); } }
        public int CurrencyBefore { set { SetParameter("currency_before", value); } }
        public int CurrencyAfter { set { SetParameter("currency_after", value); } }
        public int OwnedCount { set { SetParameter("owned_count", value); } }
    }

    public sealed class PurchaseFailedEvent : Event
    {
        public PurchaseFailedEvent() : base("purchase_failed") { }

        public string ItemId { set { SetParameter("item_id", value); } }
        public int Price { set { SetParameter("price", value); } }
        public int CurrencyBalance { set { SetParameter("currency_balance", value); } }
        public string Reason { set { SetParameter("reason", value); } }
    }

    public sealed class ItemUsedEvent : Event
    {
        public ItemUsedEvent() : base("item_used") { }

        public string ItemId { set { SetParameter("item_id", value); } }
        public int LevelNumber { set { SetParameter("level_number", value); } }
        public string Context { set { SetParameter("context", value); } }
    }

    public sealed class SessionEndEvent : Event
    {
        public SessionEndEvent() : base("session_end") { }

        public float SessionSeconds { set { SetParameter("session_seconds", value); } }
        public int EventCount { set { SetParameter("event_count", value); } }
    }
}
