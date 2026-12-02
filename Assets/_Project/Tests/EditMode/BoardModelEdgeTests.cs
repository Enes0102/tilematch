using System;
using System.Collections.Generic;
using Game.Board;
using Game.Level;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BoardModelEdgeTests
    {
        private static TilePlacement P(int x, int y, int layer, int type = 0)
        {
            return new TilePlacement(new Vector2Int(x, y), layer, type);
        }

        [Test]
        public void NullPlacementsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new BoardModel(null));
        }

        [Test]
        public void EmptyPlacementsGiveEmptyBoard()
        {
            var board = new BoardModel(new List<TilePlacement>());
            Assert.IsTrue(board.IsEmpty);
            Assert.AreEqual(0, board.CountOpen());
            Assert.IsNull(board.FindTopOpenAt(Vector2.zero));
        }

        [Test]
        public void SingleLayerBoardHasEveryTileOpen()
        {
            var placements = new List<TilePlacement>();
            for (var x = 0; x < 6; x++)
            {
                for (var y = 0; y < 3; y++)
                {
                    placements.Add(P(x, y, 0));
                }
            }

            var board = new BoardModel(placements);
            Assert.AreEqual(18, board.RemainingCount);
            Assert.AreEqual(18, board.CountOpen());
        }

        [Test]
        public void RemovingNullOrForeignTileReturnsFalse()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0) });
            var foreign = new BoardTile(99, Vector2Int.zero, 0, 0);
            Assert.IsFalse(board.Remove(null));
            Assert.IsFalse(board.Remove(foreign));
            Assert.AreEqual(1, board.RemainingCount);
        }

        [Test]
        public void ThreeLayerStackOpensOneLayerAtATime()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(0, 0, 1), P(0, 0, 2) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            Assert.IsTrue(board.Tiles[1].IsBlocked);
            Assert.IsFalse(board.Tiles[2].IsBlocked);

            board.Remove(board.Tiles[2]);
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            Assert.IsFalse(board.Tiles[1].IsBlocked);

            board.Remove(board.Tiles[1]);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void TileSeveralLayersBelowIsStillBlocked()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 1, 3) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void RemovedTileIsNeverBlockedAndNotCounted()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(0, 0, 1) });
            board.Remove(board.Tiles[0]);
            Assert.IsTrue(board.Tiles[0].IsRemoved);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
            Assert.AreEqual(1, board.RemainingCount);
            Assert.AreEqual(1, board.CountOpen());
        }

        [Test]
        public void RecalculateBlockedIsIdempotent()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1), P(5, 5, 0) });
            var before = board.CountOpen();
            board.RecalculateBlocked();
            board.RecalculateBlocked();
            Assert.AreEqual(before, board.CountOpen());
            Assert.AreEqual(3, board.RemainingCount);
        }

        [Test]
        public void FindTopOpenAtIgnoresRemovedTiles()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0) });
            board.Remove(board.Tiles[0]);
            Assert.IsNull(board.FindTopOpenAt(Vector2.zero));
        }

        [Test]
        public void FindTopOpenAtHitsTileCenterAndCorners()
        {
            var board = new BoardModel(new List<TilePlacement> { P(4, 4, 0) });
            Assert.AreSame(board.Tiles[0], board.FindTopOpenAt(new Vector2(4f, 4f)));
            Assert.AreSame(board.Tiles[0], board.FindTopOpenAt(new Vector2(4.99f, 4.99f)));
            Assert.AreSame(board.Tiles[0], board.FindTopOpenAt(new Vector2(3.01f, 3.01f)));
            Assert.IsNull(board.FindTopOpenAt(new Vector2(5.01f, 4f)));
            Assert.IsNull(board.FindTopOpenAt(new Vector2(4f, 2.99f)));
        }

        [Test]
        public void FindTopOpenAtReturnsRevealedLowerTileAfterCoverRemoved()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(0, 0, 1) });
            Assert.AreSame(board.Tiles[1], board.FindTopOpenAt(Vector2.zero));
            board.Remove(board.Tiles[1]);
            Assert.AreSame(board.Tiles[0], board.FindTopOpenAt(Vector2.zero));
        }

        [Test]
        public void BoardCanBeBuiltFromEmptyLevelDataPlacements()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            try
            {
                var board = new BoardModel(level.Placements);
                Assert.IsTrue(board.IsEmpty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(level);
            }
        }

        [Test]
        public void TileIdsAndFieldsMatchPlacementOrder()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 2), P(2, 0, 0, 1), P(4, 0, 0, 0) });
            for (var i = 0; i < board.Tiles.Count; i++)
            {
                Assert.AreEqual(i, board.Tiles[i].Id);
            }

            Assert.AreEqual(2, board.Tiles[0].TypeIndex);
            Assert.AreEqual(new Vector2Int(4, 0), board.Tiles[2].Position);
        }
    }
}
