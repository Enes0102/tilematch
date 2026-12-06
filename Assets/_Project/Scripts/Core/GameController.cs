using System;
using System.Collections.Generic;
using Game.Board;
using Game.Tray;

namespace Game.Core
{
    public enum GameState
    {
        Playing,
        Won,
        Lost
    }

    public sealed class GameController
    {
        private readonly BoardModel board;
        private readonly TrayModel tray;

        private readonly ComboModel comboModel;
        private readonly ScoreModel scoreModel;
        private readonly List<BoardTile> history = new List<BoardTile>();

        public GameController(BoardModel board, TrayModel tray) : this(board, tray, null)
        {
        }

        public GameController(BoardModel board, TrayModel tray, ScoreSettings settings)
        {
            settings = settings ?? ScoreSettings.Default;
            comboModel = new ComboModel(settings.ComboWindow);
            scoreModel = new ScoreModel(settings);
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.tray = tray ?? throw new ArgumentNullException(nameof(tray));
            State = GameState.Playing;
        }

        public event Action<BoardTile, int> TilePicked;
        public event Action<IReadOnlyList<BoardTile>> MatchMade;
        public event Action<int> ComboChanged;
        public event Action<int, int> ScoreChanged;
        public event Action LevelWon;
        public event Action LevelLost;

        public BoardModel Board => board;
        public TrayModel Tray => tray;
        public GameState State { get; private set; }
        public int Score => scoreModel.Total;
        public int Combo => comboModel.Combo;
        public float ComboTimeRemaining => comboModel.Remaining;
        public float ComboTimeRemaining01 => comboModel.Remaining01;

        public void Tick(float deltaTime)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            if (comboModel.Tick(deltaTime))
            {
                ComboChanged?.Invoke(0);
            }
        }

        public bool CanUndo => State == GameState.Playing && FindUndoIndex() >= 0;

        public bool CanShuffle
        {
            get
            {
                if (State != GameState.Playing)
                {
                    return false;
                }

                var first = -1;
                var tiles = board.Tiles;
                for (var i = 0; i < tiles.Count; i++)
                {
                    if (tiles[i].IsRemoved)
                    {
                        continue;
                    }

                    if (first < 0)
                    {
                        first = tiles[i].TypeIndex;
                    }
                    else if (tiles[i].TypeIndex != first)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private int FindUndoIndex()
        {
            for (var i = history.Count - 1; i >= 0; i--)
            {
                if (tray.Contains(history[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Returns the most recent picked tile that is still in the tray back to the board.</summary>
        public BoardTile TryUndo()
        {
            if (State != GameState.Playing)
            {
                return null;
            }

            var index = FindUndoIndex();
            if (index < 0)
            {
                return null;
            }

            var tile = history[index];
            history.RemoveRange(index, history.Count - index);
            tray.Remove(tile);
            board.Restore(tile);
            return tile;
        }

        /// <summary>Redistributes the types of the tiles still on the board. Tile positions never change.</summary>
        public bool TryShuffle(Random rng)
        {
            if (!CanShuffle)
            {
                return false;
            }

            var live = new List<BoardTile>();
            var types = new List<int>();
            var tiles = board.Tiles;
            var maxType = 0;
            for (var i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].IsRemoved)
                {
                    continue;
                }

                live.Add(tiles[i]);
                types.Add(tiles[i].TypeIndex);
                maxType = Math.Max(maxType, tiles[i].TypeIndex);
            }

            List<int> best = null;
            var bestScore = -1;
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var candidate = new List<int>(types);
                for (var i = candidate.Count - 1; i > 0; i--)
                {
                    var j = rng.Next(i + 1);
                    var swap = candidate[i];
                    candidate[i] = candidate[j];
                    candidate[j] = swap;
                }

                if (SameSequence(candidate, types))
                {
                    continue;
                }

                var score = ShuffleScore(live, candidate, maxType);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best == null)
            {
                best = new List<int>(types);
                for (var i = 1; i < best.Count; i++)
                {
                    if (best[i] != best[0])
                    {
                        var swap = best[0];
                        best[0] = best[i];
                        best[i] = swap;
                        break;
                    }
                }
            }

            for (var i = 0; i < live.Count; i++)
            {
                live[i].TypeIndex = best[i];
            }

            return true;
        }

        private static bool SameSequence(List<int> a, List<int> b)
        {
            for (var i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        // Prefers layouts where many types have three reachable tiles (open tiles + tiles already in the tray).
        private int ShuffleScore(List<BoardTile> live, List<int> candidate, int maxType)
        {
            var reachable = new int[maxType + 1];
            for (var i = 0; i < live.Count; i++)
            {
                if (!live[i].IsBlocked)
                {
                    reachable[candidate[i]]++;
                }
            }

            var score = 0;
            for (var t = 0; t <= maxType; t++)
            {
                score += Math.Min(3, reachable[t] + tray.CountOfType(t));
            }

            return score;
        }

        /// <summary>
        /// Finds a tile type the wand can complete to a match right now. Every tile on the board counts, also the ones buried
        /// under others or frozen, because the wand pulls them out. The type must fit the tray: the tiles go in one by one,
        /// so the tray may not fill up before the third one makes the match.
        /// </summary>
        public bool TryFindMagicType(out int typeIndex)
        {
            typeIndex = -1;
            if (State != GameState.Playing)
            {
                return false;
            }

            var open = new Dictionary<int, int>();
            var tiles = board.Tiles;
            for (var i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].IsRemoved)
                {
                    continue;
                }

                open.TryGetValue(tiles[i].TypeIndex, out var count);
                open[tiles[i].TypeIndex] = count + 1;
            }

            var bestScore = int.MinValue;
            foreach (var pair in open)
            {
                var inTray = tray.CountOfType(pair.Key);
                var need = TrayModel.MatchSize - inTray;
                if (need <= 0 || pair.Value < need || tray.Count + need - 1 >= tray.Capacity)
                {
                    continue;
                }

                var score = inTray * 100 - pair.Key;
                if (score > bestScore)
                {
                    bestScore = score;
                    typeIndex = pair.Key;
                }
            }

            return typeIndex >= 0;
        }

        public BoardTile FindOpenTile(int typeIndex)
        {
            var tiles = board.Tiles;
            for (var i = 0; i < tiles.Count; i++)
            {
                if (!tiles[i].IsRemoved && !tiles[i].IsBlocked && tiles[i].TypeIndex == typeIndex)
                {
                    return tiles[i];
                }
            }

            return null;
        }

        /// <summary>The next tile of this type for the wand: a free tile if there is one, otherwise the highest buried one.</summary>
        public BoardTile FindMagicTile(int typeIndex)
        {
            BoardTile best = null;
            var tiles = board.Tiles;
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                if (tile.IsRemoved || tile.TypeIndex != typeIndex)
                {
                    continue;
                }

                if (best == null || (best.IsBlocked && !tile.IsBlocked) || (best.IsBlocked == tile.IsBlocked && tile.Layer > best.Layer))
                {
                    best = tile;
                }
            }

            return best;
        }

        /// <summary>Takes a tile into the tray. With <paramref name="force"/> (the wand) a buried or frozen tile is taken as well.</summary>
        public bool TryPick(BoardTile tile, bool force = false)
        {
            if (State != GameState.Playing || tile == null || tile.IsRemoved || (tile.IsBlocked && !force) || tray.IsFull)
            {
                return false;
            }

            if (!board.Remove(tile))
            {
                return false;
            }

            var result = tray.Add(tile);
            history.Add(tile);
            TilePicked?.Invoke(tile, result.InsertIndex);

            if (result.HasMatch)
            {
                MatchMade?.Invoke(result.Matched);
                var combo = comboModel.RegisterMatch();
                ComboChanged?.Invoke(combo);
                var gained = scoreModel.AddMatch(combo);
                ScoreChanged?.Invoke(scoreModel.Total, gained);
            }

            if (board.IsEmpty && tray.Count == 0)
            {
                State = GameState.Won;
                var bonus = scoreModel.AddLevelBonus();
                ScoreChanged?.Invoke(scoreModel.Total, bonus);
                LevelWon?.Invoke();
            }
            else if (tray.IsFull)
            {
                State = GameState.Lost;
                LevelLost?.Invoke();
            }

            return true;
        }
    }
}
