using System;
using System.Collections.Generic;
using Game.Board;

namespace Game.Tray
{
    public readonly struct TrayAddResult
    {
        public TrayAddResult(int insertIndex, IReadOnlyList<BoardTile> matched)
        {
            InsertIndex = insertIndex;
            Matched = matched;
        }

        public int InsertIndex { get; }
        public IReadOnlyList<BoardTile> Matched { get; }
        public bool HasMatch => Matched != null && Matched.Count > 0;
    }

    public sealed class TrayModel
    {
        public const int DefaultCapacity = 7;
        public const int MatchSize = 3;

        private readonly List<BoardTile> items = new List<BoardTile>();

        public TrayModel(int capacity = DefaultCapacity)
        {
            Capacity = capacity;
        }

        public int Capacity { get; }
        public int Count => items.Count;
        public bool IsFull => items.Count >= Capacity;
        public IReadOnlyList<BoardTile> Items => items;

        public TrayAddResult Add(BoardTile tile)
        {
            if (tile == null)
            {
                throw new ArgumentNullException(nameof(tile));
            }

            if (IsFull)
            {
                throw new InvalidOperationException("Tray is full.");
            }

            var insertIndex = items.Count;
            for (var i = items.Count - 1; i >= 0; i--)
            {
                if (items[i].TypeIndex == tile.TypeIndex)
                {
                    insertIndex = i + 1;
                    break;
                }
            }

            items.Insert(insertIndex, tile);

            if (CountOfType(tile.TypeIndex) < MatchSize)
            {
                return new TrayAddResult(insertIndex, null);
            }

            var matched = new List<BoardTile>(MatchSize);
            for (var i = 0; i < items.Count && matched.Count < MatchSize; i++)
            {
                if (items[i].TypeIndex == tile.TypeIndex)
                {
                    matched.Add(items[i]);
                }
            }

            for (var i = 0; i < matched.Count; i++)
            {
                items.Remove(matched[i]);
            }

            return new TrayAddResult(insertIndex, matched);
        }

        public bool Contains(BoardTile tile)
        {
            return items.Contains(tile);
        }

        public bool Remove(BoardTile tile)
        {
            return items.Remove(tile);
        }

        public int CountOfType(int typeIndex)
        {
            var count = 0;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].TypeIndex == typeIndex)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
