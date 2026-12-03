using UnityEngine;

namespace LenteraDirah.Analytics
{
    /// <summary>
    /// Titik masuk tunggal untuk event tracking fitur: login harian, hadiah, dan ekonomi Kepeng.
    /// Aman dipanggil tanpa tracker (mis. saat scene dijalankan lewat tool editor).
    /// </summary>
    public static class GameEvents
    {
        public static void GameLaunch()
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("game_launch", new GameLaunchEvent
            {
                Platform = Application.platform.ToString(),
                AppVersion = Application.version,
                SessionId = tracker.SessionId
            }, $"game_launch platform={Application.platform}");
        }

        public static void DailyLogin(int streak, int daysSinceLast, bool isFirstEver)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("daily_login", new DailyLoginEvent
            {
                StreakDays = streak,
                DaysSinceLast = daysSinceLast,
                IsFirstEver = isFirstEver
            }, $"daily_login streak={streak} gap={daysSinceLast}");
        }

        public static void DailyRewardClaimed(int dayNumber, int streak, string rewardItem, int rewardAmount, int currencyAfter)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("daily_reward_claimed", new DailyRewardClaimedEvent
            {
                DayNumber = dayNumber,
                StreakDays = streak,
                RewardItem = rewardItem,
                RewardAmount = rewardAmount,
                CurrencyAfter = currencyAfter
            }, $"daily_reward_claimed hari={dayNumber} {rewardItem} x{rewardAmount}");
        }

        public static void KepengEarned(string source, int amount, int balance, int levelNumber)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("kepeng_earned", new KepengEarnedEvent
            {
                Source = source,
                Amount = amount,
                Balance = balance,
                LevelNumber = levelNumber
            }, $"kepeng_earned +{amount} ({source}) saldo={balance}");
        }

        public static void ShopOpened(string source, int currencyBalance)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("shop_opened", new ShopOpenedEvent
            {
                Source = source,
                CurrencyBalance = currencyBalance
            }, $"shop_opened dari {source} saldo={currencyBalance}");
        }

        public static void ItemPurchased(string itemId, int price, int currencyBefore, int currencyAfter, int ownedCount)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("item_purchased", new ItemPurchasedEvent
            {
                ItemId = itemId,
                Price = price,
                CurrencyBefore = currencyBefore,
                CurrencyAfter = currencyAfter,
                OwnedCount = ownedCount
            }, $"item_purchased {itemId} {price} ({currencyBefore}->{currencyAfter})");
        }

        public static void PurchaseFailed(string itemId, int price, int currencyBalance, string reason)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("purchase_failed", new PurchaseFailedEvent
            {
                ItemId = itemId,
                Price = price,
                CurrencyBalance = currencyBalance,
                Reason = reason
            }, $"purchase_failed {itemId} {reason} saldo={currencyBalance}");
        }

        public static void ItemUsed(string itemId, int levelNumber, string context)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("item_used", new ItemUsedEvent
            {
                ItemId = itemId,
                LevelNumber = levelNumber,
                Context = context
            }, $"item_used {itemId} lvl={levelNumber} ({context})");
        }

        public static void SessionEnd(float seconds, int eventCount)
        {
            AnalyticsTracker tracker = AnalyticsTracker.Instance;

            if (tracker == null)
            {
                return;
            }

            tracker.Record("session_end", new SessionEndEvent
            {
                SessionSeconds = seconds,
                EventCount = eventCount
            }, $"session_end {seconds:0}s events={eventCount}");
        }
    }
}
