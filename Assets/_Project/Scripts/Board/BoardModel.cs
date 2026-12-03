using System;
using System.Collections.Generic;
using Game.Level;
using UnityEngine;

namespace Game.Board
{
    public sealed class BoardModel
    {
        public const int TileUnits = 2;
        public const float DefaultOverlapThreshold = 0.1f;

        private readonly List<BoardTile> tiles = new List<BoardTile>();
        private readonly float overlapThreshold;
        private readonly int[][] iceNeighbors;

        public BoardModel(IReadOnlyList<TilePlacement> placements, float overlapThreshold = DefaultOverlapThreshold)
        {
            if (placements == null)
            {
                throw new ArgumentNullException(nameof(placements));
            }

            this.overlapThreshold = overlapThreshold;
            for (var i = 0; i < placements.Count; i++)
            {
                var p = placements[i];
                tiles.Add(new BoardTile(i, p.position, p.layer, p.typeIndex, p.kind));
            }

            iceNeighbors = new int[tiles.Count][];
            for (var i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].Kind != TileKind.Ice)
                {
                    continue;
                }

                var list = new List<int>();
                for (var j = 0; j < tiles.Count; j++)
                {
                    if (j != i && AreIceNeighbors(tiles[i].Position, tiles[i].Layer, tiles[j].Position, tiles[j].Layer))
                    {
                        list.Add(j);
                    }
                }

                iceNeighbors[i] = list.ToArray();
            }

            RecalculateBlocked();
        }

        public IReadOnlyList<BoardTile> Tiles => tiles;
        public int RemainingCount { get; private set; }
        public bool IsEmpty => RemainingCount == 0;

        public bool Remove(BoardTile tile)
        {
            if (tile == null || tile.IsRemoved || !tiles.Contains(tile))
            {
                return false;
            }

            tile.IsRemoved = true;
            RecalculateBlocked();
            return true;
        }

        public bool Restore(BoardTile tile)
        {
            if (tile == null || !tile.IsRemoved || !tiles.Contains(tile))
            {
                return false;
            }

            tile.IsRemoved = false;
            RecalculateBlocked();
            return true;
        }

        public void RecalculateBlocked()
        {
            var remaining = 0;
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                if (tile.IsRemoved)
                {
                    tile.IsBlocked = false;
                    tile.IsCovered = false;
                    tile.IsFrozen = false;
                    continue;
                }

                remaining++;
                var blocked = false;
                for (var j = 0; j < tiles.Count && !blocked; j++)
                {
                    var other = tiles[j];
                    if (other.IsRemoved || other.Layer <= tile.Layer)
                    {
                        continue;
                    }

                    blocked = OverlapRatio(tile.Position, other.Position) > overlapThreshold;
                }

                var frozen = IsStillFrozen(i);
                tile.IsCovered = blocked;
                tile.IsFrozen = frozen;
                tile.IsBlocked = blocked || frozen;
            }

            RemainingCount = remaining;
        }

        /// <summary>An ice tile stays frozen until one of its neighbours has been taken. One with no neighbours never freezes.</summary>
        private bool IsStillFrozen(int index)
        {
            var neighbors = iceNeighbors[index];
            if (neighbors == null || neighbors.Length == 0)
            {
                return false;
            }

            for (var k = 0; k < neighbors.Length; k++)
            {
                if (tiles[neighbors[k]].IsRemoved)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tiles on the same layer that touch each other, corners included, are ice neighbours.</summary>
        public static bool AreIceNeighbors(Vector2Int a, int layerA, Vector2Int b, int layerB)
        {
            return layerA == layerB && Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) <= TileUnits;
        }

        public int CountOpen()
        {
            var count = 0;
            for (var i = 0; i < tiles.Count; i++)
            {
                if (!tiles[i].IsRemoved && !tiles[i].IsBlocked)
                {
                    count++;
                }
            }

            return count;
        }

        public BoardTile FindTopOpenAt(Vector2 unitPoint)
        {
            BoardTile best = null;
            var half = TileUnits * 0.5f;
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                if (tile.IsRemoved || tile.IsBlocked)
                {
                    continue;
                }

                if (Mathf.Abs(unitPoint.x - tile.Position.x) > half || Mathf.Abs(unitPoint.y - tile.Position.y) > half)
                {
                    continue;
                }

                if (best == null || tile.Layer > best.Layer)
                {
                    best = tile;
                }
            }

            return best;
        }

        public static float OverlapRatio(Vector2Int a, Vector2Int b)
        {
            var overlapX = TileUnits - Mathf.Abs(a.x - b.x);
            var overlapY = TileUnits - Mathf.Abs(a.y - b.y);
            if (overlapX <= 0 || overlapY <= 0)
            {
                return 0f;
            }

            return (overlapX * overlapY) / (float)(TileUnits * TileUnits);
        }
    }
}
