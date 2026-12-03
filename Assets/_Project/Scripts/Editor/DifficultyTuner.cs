using System;
using System.Diagnostics;
using System.Text;
using Game.Level;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Game.Editor
{
    /// <summary>
    /// Finds, for every level, the layout seed (and if needed the number of fruit types) whose bot win rate is closest
    /// to the target curve, and prints the result as code for LevelPresets.
    /// </summary>
    public static class DifficultyTuner
    {
        private const int RunsPerCandidate = 200;
        private const int SeedsPerRound = 7;
        private const double Tolerance = 4.0;

        // Win rate of a casual player (one random move in five) that each level should reach.
        public static double Target(int levelIndex)
        {
            // Levels 1-30: 99% down to 72%. Levels 31-100 keep falling, from 72% to 52% at level 100.
            // Every new mechanic phase (101-150 hidden tiles, 151-200 ice) starts a little easier and falls again.
            double normal;
            if (levelIndex < 30)
            {
                normal = 99.0 - 27.0 * levelIndex / 29.0;
            }
            else if (levelIndex < 100)
            {
                normal = 72.0 - 20.0 * (levelIndex - 29) / 70.0;
            }
            else
            {
                var phaseStart = levelIndex < 150 ? 100 : 150;
                normal = (levelIndex < 150 ? 70.0 : 68.0) - 18.0 * (levelIndex - phaseStart) / 49.0;
            }

            return LevelPresets.IsHard(levelIndex) ? normal - 22.0 : normal;
        }

        [MenuItem("Tools/TileMatch/Tune Difficulty")]
        public static void Run()
        {
            var watch = Stopwatch.StartNew();
            var code = new StringBuilder();
            var summary = new StringBuilder();
            // "-tuneLevel 30" tunes only that level (1-based).
            var args = Environment.GetCommandLineArgs();
            var only = -1;
            var argIndex = Array.IndexOf(args, "-tuneLevel");
            if (argIndex >= 0 && argIndex + 1 < args.Length && int.TryParse(args[argIndex + 1], out var parsed))
            {
                only = parsed - 1;
            }

            // "-tuneFrom 31" tunes that level and every level after it (1-based).
            var from = 0;
            var fromIndex = Array.IndexOf(args, "-tuneFrom");
            if (fromIndex >= 0 && fromIndex + 1 < args.Length && int.TryParse(args[fromIndex + 1], out var parsedFrom))
            {
                from = parsedFrom - 1;
            }

            // "-tuneList 84,90,98" tunes exactly those levels (1-based).
            var listIndex = Array.IndexOf(args, "-tuneList");
            var list = listIndex >= 0 && listIndex + 1 < args.Length ? args[listIndex + 1].Split(',') : null;

            for (var i = from; i < LevelPresets.Count; i++)
            {
                if (only >= 0 && i != only)
                {
                    continue;
                }

                if (list != null && Array.IndexOf(list, (i + 1).ToString()) < 0)
                {
                    continue;
                }

                var original = LevelPresets.Get(i);
                var target = Target(i);
                var best = original;
                var bestRate = -1.0;
                var bestError = double.MaxValue;

                // Round 1: other layouts with the same settings. Round 2 (only if still off target): one type more or fewer.
                for (var round = 0; round < 7 && bestError > Tolerance; round++)
                {
                    var types = original.typeCount + (round == 0 ? 0 : (round % 2 == 1 ? -1 : 1) * ((round + 1) / 2));
                    if (types < 3 || types > original.tileCount / 3 || types > 24)
                    {
                        continue;
                    }

                    for (var k = 0; k < SeedsPerRound; k++)
                    {
                        var candidate = original;
                        candidate.typeCount = types;
                        candidate.seed = original.seed + k * 7 + round * 1000;
                        double rate;
                        try
                        {
                            GeneratedLevel level;
                            try
                            {
                                level = LevelGenerator.Generate(candidate);
                            }
                            catch (InvalidOperationException) when (candidate.shape != LevelShape.Random)
                            {
                                // This many tiles do not fit the special shape: fall back to a random layout.
                                candidate.shape = LevelShape.Random;
                                level = LevelGenerator.Generate(candidate);
                            }

                            rate = DifficultyReport.CasualWinRate(level, candidate, RunsPerCandidate, 5000 + i * 31 + k);
                        }
                        catch (InvalidOperationException)
                        {
                            continue;
                        }

                        var error = Math.Abs(rate - target);
                        if (error < bestError)
                        {
                            bestError = error;
                            best = candidate;
                            bestRate = rate;
                        }

                        if (error <= Tolerance)
                        {
                            break;
                        }
                    }
                }

                Debug.Log(string.Format("TUNE level {0,2}{1} target {2,3:0}%  best {3,3:0}%  (seed {4}, types {5} was {6})",
                    i + 1, LevelPresets.IsHard(i) ? "*" : " ", target, bestRate, best.seed, best.typeCount, original.typeCount));
                summary.AppendFormat("{0} {1:0}->{2:0}; ", i + 1, target, bestRate);
                code.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "            Make({0}, {1}, {2}, {3}, LevelShape.{4}, {5}, {6}, {7:0.00}f, {8:0.00}f, {9:0.00}f, {10:0.00}f),\n",
                    best.seed, best.tileCount, best.typeCount, best.layerCount, best.shape, best.widthUnits, best.heightUnits, best.layerDecay, best.shiftChance, best.hiddenShare, best.iceShare);
            }

            Debug.Log("TUNECODE\n" + code);
            Debug.Log("TUNEDONE " + watch.Elapsed.TotalSeconds.ToString("0") + "s");
        }
    }
}
