using System;
using System.Collections.Generic;
using System.Linq;
using Game.Board;
using UnityEngine;

namespace Game.Level
{
    public enum LevelShape
    {
        Rectangle,
        Diamond,
        Ring,
        LetterH,
        LetterT,
        Random
    }

    [Serializable]
    public struct LevelSettings
    {
        public int seed;
        public int tileCount;
        public int typeCount;
        public int layerCount;
        public LevelShape shape;
        public int widthUnits;
        public int heightUnits;
        public float layerDecay;
        public float shiftChance;

        /// <summary>Share (0 to 1) of the covered tiles that become question-mark tiles.</summary>
        public float hiddenShare;

        /// <summary>Share (0 to 1) of the tiles that become ice tiles.</summary>
        public float iceShare;
    }

    public sealed class GeneratedLevel
    {
        public GeneratedLevel(List<TilePlacement> placements, List<int> solutionOrder, int maxTrayUsage, int initialOpen, int attempts, int widthUnits, int heightUnits)
        {
            Placements = placements;
            SolutionOrder = solutionOrder;
            MaxTrayUsage = maxTrayUsage;
            InitialOpen = initialOpen;
            Attempts = attempts;
            WidthUnits = widthUnits;
            HeightUnits = heightUnits;
        }

        public List<TilePlacement> Placements { get; }
        public List<int> SolutionOrder { get; }
        public int MaxTrayUsage { get; }
        public int InitialOpen { get; }
        public int Attempts { get; }
        public int WidthUnits { get; }
        public int HeightUnits { get; }
    }

    public static class LevelGenerator
    {
        public const int MaxAttempts = 400;
        public const int SimulationsPerLayout = 25;
        public const int MaxBoardWidthUnits = 16;
        public const int MaxBoardHeightUnits = 20;
        public const int TrayCapacity = 7;

        public static GeneratedLevel Generate(LevelSettings s)
        {
            Validate(s);
            var rng = new System.Random(s.seed);
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                var layout = BuildLayout(s, rng);
                if (layout == null)
                {
                    continue;
                }

                for (var sim = 0; sim < SimulationsPerLayout; sim++)
                {
                    var result = TrySimulate(layout, rng);
                    if (result != null)
                    {
                        try
                        {
                            return Finish(s, layout, result, attempt);
                        }
                        catch (InvalidOperationException)
                        {
                            // Tray would overflow with this solution order: try another simulation.
                        }
                    }
                }
            }

            throw new InvalidOperationException("Seviye uretilemedi, seed " + s.seed);
        }

        private static void Validate(LevelSettings s)
        {
            if (s.tileCount <= 0 || s.tileCount % 3 != 0)
            {
                throw new ArgumentException("tileCount 3 un kati olmali.");
            }

            if (s.typeCount < 1 || s.typeCount > s.tileCount / 3)
            {
                throw new ArgumentException("typeCount 1 ile tileCount/3 arasinda olmali.");
            }

            if (s.layerCount < 1 || s.layerCount > s.tileCount)
            {
                throw new ArgumentException("layerCount gecersiz.");
            }

            if (s.widthUnits < 2 || s.widthUnits > MaxBoardWidthUnits || s.heightUnits < 2 || s.heightUnits > MaxBoardHeightUnits)
            {
                throw new ArgumentException("Tahta kutusu gecersiz.");
            }
        }

        private static List<(Vector2Int pos, int layer)> BuildLayout(LevelSettings s, System.Random rng)
        {
            var targets = ComputeTargets(s);
            var placed = new List<(Vector2Int pos, int layer)>();
            var pools = new List<List<Vector2Int>>();
            var previousOffset = Vector2Int.zero;

            for (var k = 0; k < s.layerCount; k++)
            {
                var offset = k == 0 ? Vector2Int.zero : ChooseOffset(rng, previousOffset, s.shiftChance);
                previousOffset = offset;
                var below = k == 0 ? null : placed.Where(t => t.layer == k - 1).Select(t => t.pos).ToList();
                var candidates = Candidates(s, offset, below, rng);
                var rest = new List<Vector2Int>();
                var taken = 0;
                foreach (var candidate in candidates)
                {
                    if (taken < targets[k] && TryPlace(placed, candidate, k))
                    {
                        taken++;
                    }
                    else
                    {
                        rest.Add(candidate);
                    }
                }

                pools.Add(rest);
                if (taken == 0)
                {
                    return null;
                }
            }

            var total = placed.Count;
            var guard = 0;
            while (total < s.tileCount && guard++ < 10000)
            {
                var open = new List<int>();
                for (var k = 0; k < pools.Count; k++)
                {
                    if (pools[k].Count > 0)
                    {
                        open.Add(k);
                    }
                }

                if (open.Count == 0)
                {
                    return null;
                }

                var layer = open[rng.Next(open.Count)];
                var next = pools[layer][0];
                pools[layer].RemoveAt(0);
                if (TryPlace(placed, next, layer))
                {
                    total++;
                }
            }

            if (total != s.tileCount)
            {
                return null;
            }

            var result = placed.OrderBy(t => t.layer).ThenBy(t => t.pos.y).ThenBy(t => t.pos.x).ToList();

            if (!AllTilesVisible(result))
            {
                return null;
            }

            var minX = result.Min(t => t.pos.x);
            var minY = result.Min(t => t.pos.y);
            for (var i = 0; i < result.Count; i++)
            {
                result[i] = (new Vector2Int(result[i].pos.x - minX, result[i].pos.y - minY), result[i].layer);
            }

            return result;
        }

        // Adds a tile only if neither it nor any tile it overlaps ends up (almost) completely covered.
        private static bool TryPlace(List<(Vector2Int pos, int layer)> placed, Vector2Int position, int layer)
        {
            placed.Add((position, layer));
            for (var i = 0; i < placed.Count; i++)
            {
                if (BoardModel.OverlapRatio(placed[i].pos, position) > 0f
                    && VisibleSamples(placed[i].pos, placed[i].layer, placed) < MinVisibleSamples)
                {
                    placed.RemoveAt(placed.Count - 1);
                    return false;
                }
            }

            return true;
        }

        public const int VisibilitySamples = 16;
        public const int MinVisibleSamples = 4;

        private static bool AllTilesVisible(List<(Vector2Int pos, int layer)> layout)
        {
            for (var i = 0; i < layout.Count; i++)
            {
                if (VisibleSamples(layout[i].pos, layout[i].layer, layout.Select(t => (t.pos, t.layer))) < MinVisibleSamples)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>How many of 16 sample points on a tile are not covered by any tile on a higher layer.</summary>
        public static int VisibleSamples(Vector2Int position, int layer, IEnumerable<(Vector2Int pos, int layer)> all)
        {
            var above = new List<Vector2Int>();
            foreach (var other in all)
            {
                if (other.layer > layer && BoardModel.OverlapRatio(position, other.pos) > 0f)
                {
                    above.Add(other.pos);
                }
            }

            var visible = 0;
            var half = BoardModel.TileUnits * 0.5f;
            for (var ix = 0; ix < 4; ix++)
            {
                for (var iy = 0; iy < 4; iy++)
                {
                    var px = position.x + (ix - 1.5f) * 0.5f * half;
                    var py = position.y + (iy - 1.5f) * 0.5f * half;
                    var covered = false;
                    for (var k = 0; k < above.Count && !covered; k++)
                    {
                        covered = Mathf.Abs(px - above[k].x) < half && Mathf.Abs(py - above[k].y) < half;
                    }

                    if (!covered)
                    {
                        visible++;
                    }
                }
            }

            return visible;
        }

        private static int[] ComputeTargets(LevelSettings s)
        {
            var weights = new double[s.layerCount];
            var sum = 0.0;
            for (var k = 0; k < s.layerCount; k++)
            {
                weights[k] = Math.Pow(Math.Max(0.05f, s.layerDecay), k);
                sum += weights[k];
            }

            var targets = new int[s.layerCount];
            var assigned = 0;
            for (var k = 0; k < s.layerCount; k++)
            {
                targets[k] = Math.Max(1, (int)Math.Round(s.tileCount * weights[k] / sum));
                assigned += targets[k];
            }

            targets[0] = Math.Max(1, targets[0] + s.tileCount - assigned);
            return targets;
        }

        // Every layer is shifted against the one below it, so no tile ever sits exactly on top of another one.
        private static Vector2Int ChooseOffset(System.Random rng, Vector2Int previous, float shiftChance)
        {
            var options = new List<Vector2Int>();
            for (var x = 0; x <= 1; x++)
            {
                for (var y = 0; y <= 1; y++)
                {
                    var o = new Vector2Int(x, y);
                    if (o != previous)
                    {
                        options.Add(o);
                    }
                }
            }

            return options[rng.Next(options.Count)];
        }

        private static List<Vector2Int> Candidates(LevelSettings s, Vector2Int offset, List<Vector2Int> below, System.Random rng)
        {
            var scored = new List<(Vector2Int pos, double score)>();
            var bias = s.shape == LevelShape.Rectangle || s.shape == LevelShape.Diamond ? 0.8 : 0.0;
            for (var x = offset.x; x <= s.widthUnits - BoardModel.TileUnits; x += BoardModel.TileUnits)
            {
                for (var y = offset.y; y <= s.heightUnits - BoardModel.TileUnits; y += BoardModel.TileUnits)
                {
                    var u = (x + 1) / (double)s.widthUnits;
                    var v = (y + 1) / (double)s.heightUnits;
                    if (!Inside(s.shape, u, v))
                    {
                        continue;
                    }

                    var pos = new Vector2Int(x, y);
                    var score = rng.NextDouble();
                    if (below != null)
                    {
                        var support = 0;
                        for (var i = 0; i < below.Count; i++)
                        {
                            if (BoardModel.OverlapRatio(pos, below[i]) > BoardModel.DefaultOverlapThreshold)
                            {
                                support++;
                            }
                        }

                        if (support == 0)
                        {
                            continue;
                        }

                        score += 0.15 * support;
                    }

                    var dx = u - 0.5;
                    var dy = v - 0.5;
                    score += bias * (1.0 - Math.Sqrt(dx * dx + dy * dy) * 2.0);
                    scored.Add((pos, score));
                }
            }

            return scored.OrderByDescending(t => t.score).Select(t => t.pos).ToList();
        }

        private static bool Inside(LevelShape shape, double u, double v)
        {
            switch (shape)
            {
                case LevelShape.Diamond:
                    return Math.Abs(u - 0.5) + Math.Abs(v - 0.5) <= 0.5;
                case LevelShape.Ring:
                    return Math.Max(Math.Abs(u - 0.5), Math.Abs(v - 0.5)) * 2.0 >= 0.42;
                case LevelShape.LetterH:
                    return u < 0.32 || u > 0.68 || (v > 0.38 && v < 0.62);
                case LevelShape.LetterT:
                    return v > 0.7 || (u > 0.34 && u < 0.66);
                default:
                    return true;
            }
        }

        private sealed class SimResult
        {
            public List<int> Order;
            public int[] GroupOfTile;
        }

        private static SimResult TrySimulate(List<(Vector2Int pos, int layer)> layout, System.Random rng)
        {
            var placements = new List<TilePlacement>(layout.Count);
            foreach (var t in layout)
            {
                placements.Add(new TilePlacement(t.pos, t.layer, 0));
            }

            var board = new BoardModel(placements);
            var order = new List<int>(layout.Count);
            var groupOf = new int[layout.Count];
            var group = 0;
            var open = new List<BoardTile>();
            while (!board.IsEmpty)
            {
                open.Clear();
                foreach (var tile in board.Tiles)
                {
                    if (!tile.IsRemoved && !tile.IsBlocked)
                    {
                        open.Add(tile);
                    }
                }

                if (open.Count < 3)
                {
                    return null;
                }

                for (var i = 0; i < 3; i++)
                {
                    var j = i + rng.Next(open.Count - i);
                    (open[i], open[j]) = (open[j], open[i]);
                }

                for (var i = 0; i < 3; i++)
                {
                    order.Add(open[i].Id);
                    groupOf[open[i].Id] = group;
                    board.Remove(open[i]);
                }

                group++;
            }

            return new SimResult { Order = order, GroupOfTile = groupOf };
        }

        /// <summary>
        /// Turns some tiles into ice or question-mark tiles. An ice tile is only chosen when one of its neighbours is taken
        /// earlier in the solution, so the solution stays valid. Without any share set, nothing changes.
        /// </summary>
        private static void AssignKinds(LevelSettings s, List<TilePlacement> placements, List<int> order)
        {
            if (s.iceShare <= 0f && s.hiddenShare <= 0f)
            {
                return;
            }

            var rng = new System.Random(s.seed * 17 + 3);
            var n = placements.Count;
            var position = new int[n];
            for (var i = 0; i < order.Count; i++)
            {
                position[order[i]] = i;
            }

            var kinds = new TileKind[n];
            if (s.iceShare > 0f)
            {
                var candidates = new List<int>();
                for (var i = 0; i < n; i++)
                {
                    for (var j = 0; j < n; j++)
                    {
                        if (j != i && position[j] < position[i] &&
                            BoardModel.AreIceNeighbors(placements[i].position, placements[i].layer, placements[j].position, placements[j].layer))
                        {
                            candidates.Add(i);
                            break;
                        }
                    }
                }

                Shuffle(candidates, rng);
                var count = Math.Min(candidates.Count, Math.Max(1, (int)Math.Round(n * s.iceShare)));
                for (var k = 0; k < count; k++)
                {
                    kinds[candidates[k]] = TileKind.Ice;
                }
            }

            if (s.hiddenShare > 0f)
            {
                var plain = new BoardModel(placements);
                var covered = new List<int>();
                for (var i = 0; i < n; i++)
                {
                    if (kinds[i] == TileKind.Normal && plain.Tiles[i].IsBlocked)
                    {
                        covered.Add(i);
                    }
                }

                Shuffle(covered, rng);
                var count = Math.Min(covered.Count, Math.Max(1, (int)Math.Round(covered.Count * s.hiddenShare)));
                for (var k = 0; k < count; k++)
                {
                    kinds[covered[k]] = TileKind.Hidden;
                }
            }

            for (var i = 0; i < n; i++)
            {
                var p = placements[i];
                p.kind = kinds[i];
                placements[i] = p;
            }
        }

        private static void Shuffle(List<int> list, System.Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static GeneratedLevel Finish(LevelSettings s, List<(Vector2Int pos, int layer)> layout, SimResult sim, int attempt)
        {
            var groups = layout.Count / 3;
            var perType = new int[s.typeCount];
            for (var i = 0; i < groups; i++)
            {
                perType[i % s.typeCount]++;
            }

            var slots = new List<int>(groups);
            for (var t = 0; t < s.typeCount; t++)
            {
                for (var c = 0; c < perType[t]; c++)
                {
                    slots.Add(t);
                }
            }

            var rng = new System.Random(s.seed * 31 + 7);
            for (var i = slots.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            var placements = new List<TilePlacement>(layout.Count);
            for (var i = 0; i < layout.Count; i++)
            {
                placements.Add(new TilePlacement(layout[i].pos, layout[i].layer, slots[sim.GroupOfTile[i]]));
            }

            AssignKinds(s, placements, sim.Order);

            var board = new BoardModel(placements);
            var initialOpen = board.CountOpen();
            var tray = new Game.Tray.TrayModel(TrayCapacity);
            var peak = 0;
            foreach (var id in sim.Order)
            {
                var tile = board.Tiles[id];
                if (tile.IsBlocked || tile.IsRemoved)
                {
                    throw new InvalidOperationException("Cozum sirasi gecersiz.");
                }

                tray.Add(tile);
                peak = Math.Max(peak, tray.Count);
                board.Remove(tile);
            }

            if (!board.IsEmpty || tray.Count != 0)
            {
                throw new InvalidOperationException("Cozum tahtayi bosaltmadi.");
            }

            var width = layout.Max(t => t.pos.x) + BoardModel.TileUnits;
            var height = layout.Max(t => t.pos.y) + BoardModel.TileUnits;
            return new GeneratedLevel(placements, sim.Order, peak, initialOpen, attempt, width, height);
        }
    }
}
