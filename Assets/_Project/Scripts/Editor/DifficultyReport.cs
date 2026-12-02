using System;
using System.Collections.Generic;
using System.Text;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Plays every level many times with simple bots and reports how often they win. Power-ups and the combo timer are
    /// ignored, so the numbers describe the raw board difficulty.
    /// </summary>
    public static class DifficultyReport
    {
        private const int RunsPerStrategy = 120;

        private enum Strategy
        {
            Random,
            Casual,
            Expert
        }

        private sealed class Result
        {
            public int Wins;
            public int Runs;
            public double PeakSum;
            public double MovesSum;
            public double MovesOnLossSum;
            public int Losses;
        }

        [MenuItem("Tools/TileMatch/Difficulty Report")]
        public static void Run()
        {
            var csv = new StringBuilder("level,hard,tiles,types,layers,open,random,casual,expert,expertPeak,casualMovesOnLoss\n");
            for (var i = 0; i < LevelPresets.Count; i++)
            {
                var settings = LevelPresets.Get(i);
                var level = LevelGenerator.Generate(settings);

                var random = Simulate(level, settings, Strategy.Random, 1000 + i);
                var casual = Simulate(level, settings, Strategy.Casual, 2000 + i);
                var expert = Simulate(level, settings, Strategy.Expert, 3000 + i);

                var line = string.Format(
                    "level {0,2}{1} tiles {2,3} types {3,2} layers {4} open {5,2} | random {6,3:0}% casual {7,3:0}% expert {8,3:0}% | expert peak tray {9:0.0} | casual loses after {10:0} of {11} moves",
                    i + 1, LevelPresets.IsHard(i) ? "*" : " ", settings.tileCount, settings.typeCount, settings.layerCount, level.InitialOpen,
                    Percent(random), Percent(casual), Percent(expert), expert.PeakSum / expert.Runs,
                    casual.Losses > 0 ? casual.MovesOnLossSum / casual.Losses : 0.0, settings.tileCount);
                Debug.Log("DIFF " + line);
                csv.AppendFormat("{0},{1},{2},{3},{4},{5},{6:0.0},{7:0.0},{8:0.0},{9:0.0},{10:0.0}\n",
                    i + 1, LevelPresets.IsHard(i) ? 1 : 0, settings.tileCount, settings.typeCount, settings.layerCount, level.InitialOpen,
                    Percent(random), Percent(casual), Percent(expert), expert.PeakSum / expert.Runs,
                    casual.Losses > 0 ? casual.MovesOnLossSum / casual.Losses : 0.0);
            }

            Debug.Log("DIFFCSV\n" + csv);
        }

        /// <summary>Share of games (0-100) a casual bot wins on this level.</summary>
        public static double CasualWinRate(GeneratedLevel level, LevelSettings settings, int runs, int seed)
        {
            return Percent(Simulate(level, settings, Strategy.Casual, seed, runs));
        }

        private static double Percent(Result r)
        {
            return 100.0 * r.Wins / Math.Max(1, r.Runs);
        }

        private static Result Simulate(GeneratedLevel level, LevelSettings settings, Strategy strategy, int seed, int runs = RunsPerStrategy)
        {
            var result = new Result();
            var rng = new System.Random(seed);
            for (var run = 0; run < runs; run++)
            {
                var board = new BoardModel(level.Placements);
                var tray = new TrayModel();
                var controller = new GameController(board, tray);
                var peak = 0;
                var moves = 0;
                while (controller.State == GameState.Playing)
                {
                    var tile = Choose(controller, settings.typeCount, strategy, rng);
                    if (tile == null || !controller.TryPick(tile))
                    {
                        break;
                    }

                    moves++;
                    peak = Math.Max(peak, tray.Count);
                }

                result.Runs++;
                result.PeakSum += peak;
                result.MovesSum += moves;
                if (controller.State == GameState.Won)
                {
                    result.Wins++;
                }
                else
                {
                    result.Losses++;
                    result.MovesOnLossSum += moves;
                }
            }

            return result;
        }

        private static BoardTile Choose(GameController controller, int typeCount, Strategy strategy, System.Random rng)
        {
            var tiles = controller.Board.Tiles;
            var open = new List<BoardTile>();
            var openOfType = new int[typeCount];
            for (var i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                if (!t.IsRemoved && !t.IsBlocked)
                {
                    open.Add(t);
                    openOfType[t.TypeIndex]++;
                }
            }

            if (open.Count == 0)
            {
                return null;
            }

            // Casual players misjudge about one move in five; random players always do.
            var noise = strategy == Strategy.Random ? 1.0 : strategy == Strategy.Casual ? 0.2 : 0.0;
            if (rng.NextDouble() < noise)
            {
                return open[rng.Next(open.Count)];
            }

            var tray = controller.Tray;
            BoardTile best = null;
            var bestScore = double.MinValue;
            for (var i = 0; i < open.Count; i++)
            {
                var t = open[i];
                var inTray = tray.CountOfType(t.TypeIndex);
                double score = 0;
                if (inTray == 2)
                {
                    score += 1000;
                }
                else if (tray.Count >= tray.Capacity - 1)
                {
                    score -= 5000; // would fill the tray without a match
                }
                else if (inTray == 1)
                {
                    score += openOfType[t.TypeIndex] >= 2 ? 120 : 20;
                }
                else
                {
                    // Starting a new type: only sensible when three of it are reachable.
                    score += openOfType[t.TypeIndex] >= 3 ? 60 : -20;
                    if (tray.Count >= 4)
                    {
                        score -= 80;
                    }
                }

                score += openOfType[t.TypeIndex] * 2;
                score += t.Layer * 4; // digging down opens the board
                score += rng.NextDouble();
                if (score > bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }

            return best;
        }
    }
}
