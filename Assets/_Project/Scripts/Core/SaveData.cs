using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>What a won level did to the daily streak.</summary>
    public struct StreakResult
    {
        /// <summary>The streak after this win.</summary>
        public int Count;

        /// <summary>True when this win was the first of the day (the streak went up or started).</summary>
        public bool CountedToday;

        /// <summary>The kind of the power-up granted at a streak milestone, or -1 when none was.</summary>
        public int RewardKind;
    }

    /// <summary>Persistent player progress: unlocked levels, best stars per level, the power-up inventory, coins, the daily streak and the daily level.</summary>
    public static class SaveData
    {
        public const int PowerKinds = 3;
        public const int MaxStars = 3;

        private const string UnlockedKey = "TileMatch.Unlocked";
        private const string LegacyLevelKey = "TileMatch.Level";
        private const string ClearedKey = "TileMatch.Cleared.";
        private const string PowerKey = "TileMatch.Power.";
        private const string PowerInitKey = "TileMatch.PowerInit2";
        private const string CoinsKey = "TileMatch.Coins";
        private const string CoinsInitKey = "TileMatch.CoinsInit";
        private const string StreakCountKey = "TileMatch.Streak.Count";
        private const string StreakLastKey = "TileMatch.Streak.Last";
        private const string StreakClaimedKey = "TileMatch.Streak.Claimed";
        private const string DailyDateKey = "TileMatch.Daily.Date";
        private const string DailyStarsKey = "TileMatch.Daily.Stars";
        private const string DailyWinsKey = "TileMatch.Daily.Wins";
        private const string StreakBestKey = "TileMatch.Streak.Best";
        private const string FirstTryKey = "TileMatch.Stats.FirstTry";
        private const string ProfileNameKey = "TileMatch.Profile.Name";
        private const string ProfileAvatarKey = "TileMatch.Profile.Avatar";

        public const int NameMaxLength = 12;
        public const string DefaultName = "Player";

        public const int RewardEvery = 5;

        private static readonly int[] StartingPower = { 1, 1, 1 };

        /// <summary>Number of levels the player may open (at least 1).</summary>
        public static int GetUnlocked(int levelCount)
        {
            int unlocked;
            if (PlayerPrefs.HasKey(UnlockedKey))
            {
                unlocked = PlayerPrefs.GetInt(UnlockedKey, 1);
            }
            else
            {
                unlocked = PlayerPrefs.GetInt(LegacyLevelKey, 0) + 1;
            }

            return Mathf.Clamp(unlocked, 1, Mathf.Max(1, levelCount));
        }

        public static bool IsCleared(int levelIndex)
        {
            return PlayerPrefs.GetInt(ClearedKey + levelIndex, 0) > 0;
        }

        /// <summary>Best star count of a cleared level, 0 when never cleared.</summary>
        public static int GetStars(int levelIndex)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(ClearedKey + levelIndex, 0) - 1, 0, MaxStars);
        }

        public static int TotalStars(int levelCount)
        {
            var total = 0;
            for (var i = 0; i < levelCount; i++)
            {
                total += GetStars(i);
            }

            return total;
        }

        public static int GetPower(int kind)
        {
            EnsurePowerInit();
            return Mathf.Max(0, PlayerPrefs.GetInt(PowerKey + kind, 0));
        }

        public static void SetPower(int kind, int count)
        {
            EnsurePowerInit();
            PlayerPrefs.SetInt(PowerKey + kind, Mathf.Max(0, count));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Records a finished level. Clearing every fifth level (5, 10, 15 ...) for the first time grants one power-up,
        /// cycling Undo, Shuffle, Wand. Replays and stars never grant anything. Returns how many of each kind were granted.
        /// </summary>
        public static int[] Complete(int levelIndex, int stars, int levelCount)
        {
            EnsurePowerInit();
            stars = Mathf.Clamp(stars, 0, MaxStars);
            var granted = new int[PowerKinds];
            var wasCleared = IsCleared(levelIndex);
            var previous = GetStars(levelIndex);

            if (!wasCleared && (levelIndex + 1) % RewardEvery == 0)
            {
                granted[((levelIndex + 1) / RewardEvery - 1) % PowerKinds]++;
            }

            for (var i = 0; i < PowerKinds; i++)
            {
                if (granted[i] > 0)
                {
                    PlayerPrefs.SetInt(PowerKey + i, GetPower(i) + granted[i]);
                }
            }

            if (!wasCleared || stars > previous)
            {
                PlayerPrefs.SetInt(ClearedKey + levelIndex, stars + 1);
            }

            var unlocked = Mathf.Max(GetUnlocked(levelCount), Mathf.Min(levelIndex + 2, Mathf.Max(1, levelCount)));
            PlayerPrefs.SetInt(UnlockedKey, unlocked);
            PlayerPrefs.Save();
            return granted;
        }

        // ---- Coins ----

        public static int GetCoins()
        {
            EnsureCoinInit();
            return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            var total = (long)GetCoins() + amount;
            PlayerPrefs.SetInt(CoinsKey, (int)Math.Min(total, 999999999L));
            PlayerPrefs.Save();
        }

        /// <summary>Takes the price off the balance. Returns false, and changes nothing, when there are not enough coins.</summary>
        public static bool TrySpendCoins(int price)
        {
            if (price < 0 || GetCoins() < price)
            {
                return false;
            }

            PlayerPrefs.SetInt(CoinsKey, GetCoins() - price);
            PlayerPrefs.Save();
            return true;
        }

        // ---- Dates ----

        /// <summary>A date as a yyyyMMdd number (local date), the form the streak and the daily level are stored in.</summary>
        public static int TodayKey(DateTime date)
        {
            return date.Year * 10000 + date.Month * 100 + date.Day;
        }

        /// <summary>The number of days from 1 January 2000 to a yyyyMMdd date, or -1 when the number is not a real date.</summary>
        public static int DayNumber(int key)
        {
            try
            {
                var date = new DateTime(key / 10000, key / 100 % 100, key % 100);
                return (int)(date - new DateTime(2000, 1, 1)).TotalDays;
            }
            catch (ArgumentOutOfRangeException)
            {
                return -1;
            }
        }

        // ---- Streak ----

        /// <summary>The streak to show today: it counts as lost (0) once a whole day has been skipped.</summary>
        public static int GetStreak(int today)
        {
            var last = PlayerPrefs.GetInt(StreakLastKey, 0);
            var count = Mathf.Max(0, PlayerPrefs.GetInt(StreakCountKey, 0));
            if (last == 0 || count == 0)
            {
                return 0;
            }

            var gap = DayNumber(today) - DayNumber(last);
            return gap > 1 ? 0 : count;
        }

        /// <summary>True when a level was already won today (the streak is safe for today).</summary>
        public static bool WonToday(int today)
        {
            return today != 0 && PlayerPrefs.GetInt(StreakLastKey, 0) == today && PlayerPrefs.GetInt(StreakCountKey, 0) > 0;
        }

        /// <summary>
        /// Records a won level for the streak. The first win of a day raises the streak by one (a skipped day starts it over at 1;
        /// a clock set back changes nothing). Every <see cref="CoinSettings.StreakRewardEvery"/> days one random power-up is
        /// granted, once per milestone.
        /// </summary>
        public static StreakResult RegisterWin(int today)
        {
            EnsurePowerInit();
            var result = new StreakResult { RewardKind = -1 };
            var last = PlayerPrefs.GetInt(StreakLastKey, 0);
            var count = Mathf.Max(0, PlayerPrefs.GetInt(StreakCountKey, 0));
            var claimed = Mathf.Max(0, PlayerPrefs.GetInt(StreakClaimedKey, 0));

            if (last == 0 || count == 0)
            {
                count = 1;
                claimed = 0;
                result.CountedToday = true;
            }
            else
            {
                var gap = DayNumber(today) - DayNumber(last);
                if (gap == 1)
                {
                    count++;
                    result.CountedToday = true;
                }
                else if (gap > 1)
                {
                    count = 1;
                    claimed = 0;
                    result.CountedToday = true;
                }
            }

            result.Count = count;
            if (!result.CountedToday)
            {
                return result;
            }

            if (count % CoinSettings.StreakRewardEvery == 0 && count > claimed)
            {
                claimed = count;
                result.RewardKind = new System.Random(today * 31 + count).Next(PowerKinds);
                PlayerPrefs.SetInt(PowerKey + result.RewardKind, GetPower(result.RewardKind) + 1);
            }

            PlayerPrefs.SetInt(StreakLastKey, today);
            PlayerPrefs.SetInt(StreakCountKey, count);
            PlayerPrefs.SetInt(StreakClaimedKey, claimed);
            if (count > PlayerPrefs.GetInt(StreakBestKey, 0))
            {
                PlayerPrefs.SetInt(StreakBestKey, count);
            }

            PlayerPrefs.Save();
            return result;
        }

        /// <summary>
        /// For the streak page: which days of this week (Monday first) belong to the running streak. <paramref name="todayIndex"/>
        /// is today's place in that week (0 = Monday, 6 = Sunday).
        /// </summary>
        public static bool[] StreakWeek(int today, out int todayIndex)
        {
            var days = new bool[7];
            todayIndex = 0;
            var todayNumber = DayNumber(today);
            if (todayNumber < 0)
            {
                return days;
            }

            // 1 January 2000 was a Saturday, which is 5 when Monday counts as 0.
            todayIndex = (todayNumber + 5) % 7;
            var count = GetStreak(today);
            var last = DayNumber(PlayerPrefs.GetInt(StreakLastKey, 0));
            if (count <= 0 || last < 0)
            {
                return days;
            }

            var weekStart = todayNumber - todayIndex;
            for (var i = 0; i < 7; i++)
            {
                var day = weekStart + i;
                days[i] = day <= todayNumber && day <= last && day > last - count;
            }

            return days;
        }

        // ---- Daily level ----

        public static bool IsDailyCleared(int today)
        {
            return today != 0 && PlayerPrefs.GetInt(DailyDateKey, 0) == today;
        }

        public static int GetDailyStars(int today)
        {
            return IsDailyCleared(today) ? Mathf.Clamp(PlayerPrefs.GetInt(DailyStarsKey, 0), 0, MaxStars) : 0;
        }

        /// <summary>
        /// Records the day's daily level as won: two random power-ups (the two picks are independent, so both can be the same
        /// kind). Returns how many of each kind were granted, and all zeros when today's was already cleared.
        /// </summary>
        public static int[] CompleteDaily(int today, int stars)
        {
            EnsurePowerInit();
            var granted = new int[PowerKinds];
            if (today == 0 || IsDailyCleared(today))
            {
                return granted;
            }

            var random = new System.Random(today * 7 + 13);
            granted[random.Next(PowerKinds)]++;
            granted[random.Next(PowerKinds)]++;
            for (var i = 0; i < PowerKinds; i++)
            {
                if (granted[i] > 0)
                {
                    PlayerPrefs.SetInt(PowerKey + i, GetPower(i) + granted[i]);
                }
            }

            PlayerPrefs.SetInt(DailyDateKey, today);
            PlayerPrefs.SetInt(DailyStarsKey, Mathf.Clamp(stars, 0, MaxStars));
            PlayerPrefs.SetInt(DailyWinsKey, GetDailyWins() + 1);
            PlayerPrefs.Save();
            return granted;
        }

        // ---- Profile and statistics ----

        /// <summary>How many daily levels the player has won.</summary>
        public static int GetDailyWins()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(DailyWinsKey, 0));
        }

        /// <summary>The longest streak ever reached (never lower than the streak running today).</summary>
        public static int GetBestStreak(int today)
        {
            return Mathf.Max(PlayerPrefs.GetInt(StreakBestKey, 0), GetStreak(today));
        }

        /// <summary>How many levels were cleared on the very first try.</summary>
        public static int GetFirstTryWins()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(FirstTryKey, 0));
        }

        /// <summary>
        /// Counts a first-try win. It counts only when the level is cleared for the first time and no attempt was lost or
        /// restarted before. Call it before <see cref="Complete"/>, which marks the level as cleared. Returns whether it counted.
        /// </summary>
        public static bool CountFirstTryWin(int levelIndex, bool firstTry)
        {
            if (!firstTry || IsCleared(levelIndex))
            {
                return false;
            }

            PlayerPrefs.SetInt(FirstTryKey, GetFirstTryWins() + 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>A name made fit for the profile: trimmed, at most <see cref="NameMaxLength"/> characters, never empty.</summary>
        public static string CleanName(string raw)
        {
            var name = (raw ?? string.Empty).Trim();
            if (name.Length > NameMaxLength)
            {
                name = name.Substring(0, NameMaxLength).TrimEnd();
            }

            return name.Length == 0 ? DefaultName : name;
        }

        public static string GetProfileName()
        {
            return CleanName(PlayerPrefs.GetString(ProfileNameKey, DefaultName));
        }

        public static void SetProfileName(string name)
        {
            PlayerPrefs.SetString(ProfileNameKey, CleanName(name));
            PlayerPrefs.Save();
        }

        /// <summary>Index of the picture picked for the profile (a tile of the current tile set).</summary>
        public static int GetAvatar()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(ProfileAvatarKey, 0));
        }

        public static void SetAvatar(int index)
        {
            PlayerPrefs.SetInt(ProfileAvatarKey, Mathf.Max(0, index));
            PlayerPrefs.Save();
        }

        public static void ResetAll(int levelCount)
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(LegacyLevelKey);
            PlayerPrefs.DeleteKey(PowerInitKey);
            PlayerPrefs.DeleteKey(CoinsKey);
            PlayerPrefs.DeleteKey(CoinsInitKey);
            PlayerPrefs.DeleteKey(StreakCountKey);
            PlayerPrefs.DeleteKey(StreakLastKey);
            PlayerPrefs.DeleteKey(StreakClaimedKey);
            PlayerPrefs.DeleteKey(DailyDateKey);
            PlayerPrefs.DeleteKey(DailyStarsKey);
            PlayerPrefs.DeleteKey(DailyWinsKey);
            PlayerPrefs.DeleteKey(StreakBestKey);
            PlayerPrefs.DeleteKey(FirstTryKey);
            PlayerPrefs.DeleteKey(ProfileNameKey);
            PlayerPrefs.DeleteKey(ProfileAvatarKey);
            for (var i = 0; i < levelCount; i++)
            {
                PlayerPrefs.DeleteKey(ClearedKey + i);
            }

            for (var i = 0; i < PowerKinds; i++)
            {
                PlayerPrefs.DeleteKey(PowerKey + i);
            }

            PlayerPrefs.Save();
        }

        private static void EnsureCoinInit()
        {
            if (PlayerPrefs.GetInt(CoinsInitKey, 0) != 0)
            {
                return;
            }

            PlayerPrefs.SetInt(CoinsKey, CoinSettings.StartingCoins);
            PlayerPrefs.SetInt(CoinsInitKey, 1);
        }

        private static void EnsurePowerInit()
        {
            if (PlayerPrefs.GetInt(PowerInitKey, 0) != 0)
            {
                return;
            }

            for (var i = 0; i < PowerKinds; i++)
            {
                PlayerPrefs.SetInt(PowerKey + i, StartingPower[i]);
            }

            PlayerPrefs.SetInt(PowerInitKey, 1);
        }
    }
}
