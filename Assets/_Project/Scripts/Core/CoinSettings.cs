using UnityEngine;

namespace Game.Core
{
    /// <summary>The coin economy in one place: what clearing a level pays and what the power-ups cost. Tune the numbers here.</summary>
    public static class CoinSettings
    {
        /// <summary>Coins every new player starts with, enough for a first purchase in the shop.</summary>
        public const int StartingCoins = 50;

        /// <summary>Paid on the first clear of a level: base plus a bonus for every star.</summary>
        public const int FirstClearBase = 10;
        public const int PerStar = 5;

        /// <summary>Paid on every later clear of a level that was already cleared.</summary>
        public const int ReplayReward = 5;

        /// <summary>Hard levels (every fifth) pay this many times more.</summary>
        public const int HardMultiplier = 2;

        /// <summary>Paid for the first clear of the day's daily level.</summary>
        public const int DailyReward = 50;

        /// <summary>A streak reward (one random power-up) comes at every multiple of this many days.</summary>
        public const int StreakRewardEvery = 5;

        // Price of one Undo, Shuffle and Wand, in the order of the power-up kinds.
        private static readonly int[] Prices = { 30, 40, 60 };

        public static int PriceOf(int kind)
        {
            return Prices[Mathf.Clamp(kind, 0, Prices.Length - 1)];
        }

        /// <summary>The price of the cheapest power-up: the shop only opens when the player can afford this.</summary>
        public static int CheapestPrice
        {
            get
            {
                var cheapest = int.MaxValue;
                for (var i = 0; i < Prices.Length; i++)
                {
                    cheapest = Mathf.Min(cheapest, Prices[i]);
                }

                return cheapest;
            }
        }

        public static int LevelReward(int stars, bool firstClear, bool hard)
        {
            var coins = firstClear ? FirstClearBase + PerStar * Mathf.Clamp(stars, 0, SaveData.MaxStars) : ReplayReward;
            return hard ? coins * HardMultiplier : coins;
        }
    }
}
