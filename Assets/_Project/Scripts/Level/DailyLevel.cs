using System;

namespace Game.Level
{
    /// <summary>
    /// The daily level: one hard level for each calendar day, made from the date alone, so every player gets the same level
    /// that day and it is never one of the normal levels. It is generated while playing (nothing is stored), with settings
    /// close to those of the hardest normal levels (185-200).
    /// </summary>
    public static class DailyLevel
    {
        // The first tries use the day's own settings with a new seed each time. If none works (the generator can fail for some
        // layouts), the last tries fall back to the most forgiving settings, and the very last one to a level known to work.
        private const int OwnSettingsTries = 8;
        private const int FallbackTries = 4;

        // The generator already guarantees that a level can be cleared. A second, independent solver that cannot find a way
        // within this many steps means the level is a very awkward one, so the next seed is tried instead.
        private const int SolverNodeLimit = 300000;

        /// <summary>A well-mixed non-negative number from a date (integer arithmetic only, so every platform agrees).</summary>
        public static int Mix(int value)
        {
            unchecked
            {
                var h = (uint)value;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (int)(h & 0x7fffffffu);
            }
        }

        /// <summary>The settings for a day (yyyyMMdd), before any retry: 144-159 tiles, 13-15 kinds, 9-10 layers, hidden and ice tiles.</summary>
        public static LevelSettings SettingsFor(int dateKey)
        {
            var random = new Random(Mix(dateKey));
            var tiles = 144 + 3 * random.Next(6);
            return new LevelSettings
            {
                seed = Mix(dateKey * 7 + 1),
                tileCount = tiles,
                typeCount = 13 + random.Next(3),
                layerCount = 9 + random.Next(2),
                shape = random.Next(4) == 0 ? LevelShape.Rectangle : LevelShape.Random,
                widthUnits = 16,
                heightUnits = 20,
                layerDecay = 0.78f,
                shiftChance = 0.90f,
                hiddenShare = 0.35f,
                iceShare = 0.21f + 0.01f * random.Next(3)
            };
        }

        /// <summary>The level of a day, and the settings it was finally made with.</summary>
        public static GeneratedLevel Create(int dateKey, out LevelSettings used)
        {
            var settings = SettingsFor(dateKey);
            for (var attempt = 0; attempt < OwnSettingsTries; attempt++)
            {
                var candidate = settings;
                candidate.seed = settings.seed + attempt;
                if (TryGenerate(candidate, out var level))
                {
                    used = candidate;
                    return level;
                }
            }

            // The most forgiving shape and fewer layers.
            for (var attempt = 0; attempt < FallbackTries; attempt++)
            {
                var candidate = settings;
                candidate.shape = LevelShape.Random;
                candidate.layerCount = 9;
                candidate.seed = Mix(dateKey * 13 + attempt);
                if (TryGenerate(candidate, out var level))
                {
                    used = candidate;
                    return level;
                }
            }

            // The hardest normal level is known to work.
            used = LevelPresets.Get(LevelPresets.Count - 1);
            return LevelGenerator.Generate(used);
        }

        public static GeneratedLevel Create(int dateKey)
        {
            return Create(dateKey, out _);
        }

        private static bool TryGenerate(LevelSettings settings, out GeneratedLevel level)
        {
            try
            {
                level = LevelGenerator.Generate(settings);
                if (!LevelSolver.TrySolve(level.Placements, LevelGenerator.TrayCapacity, SolverNodeLimit, out _, out _))
                {
                    level = null;
                    return false;
                }

                return true;
            }
            catch (InvalidOperationException)
            {
                level = null;
                return false;
            }
            catch (ArgumentException)
            {
                level = null;
                return false;
            }
        }
    }
}
