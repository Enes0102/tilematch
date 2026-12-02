using UnityEngine;

namespace Game.Core
{
    /// <summary>Persistent player progress: unlocked levels, best stars per level and the power-up inventory.</summary>
    public static class SaveData
    {
        public const int PowerKinds = 3;
        public const int MaxStars = 3;

        private const string UnlockedKey = "TileMatch.Unlocked";
        private const string LegacyLevelKey = "TileMatch.Level";
        private const string ClearedKey = "TileMatch.Cleared.";
        private const string PowerKey = "TileMatch.Power.";
        private const string PowerInitKey = "TileMatch.PowerInit2";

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

        public static void ResetAll(int levelCount)
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(LegacyLevelKey);
            PlayerPrefs.DeleteKey(PowerInitKey);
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
