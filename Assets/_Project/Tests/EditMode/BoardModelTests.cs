using System.Collections.Generic;
using Game.Board;
using Game.Level;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BoardModelTests
    {
        private static TilePlacement P(int x, int y, int layer, int type = 0)
        {
            return new TilePlacement(new Vector2Int(x, y), layer, type);
        }

        [Test]
        public void SameLayerTilesNeverBlockEachOther()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 0), P(0, 1, 0) });
            Assert.AreEqual(3, board.CountOpen());
        }

        [Test]
        public void FullyCoveredTileIsBlocked()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(0, 0, 1) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            Assert.IsFalse(board.Tiles[1].IsBlocked);
        }

        [Test]
        public void LowerLayerNeverBlocksUpperLayer()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 1), P(0, 0, 0) });
            Assert.IsFalse(board.Tiles[0].IsBlocked);
            Assert.IsTrue(board.Tiles[1].IsBlocked);
        }

        [Test]
        public void HalfCellShiftedOverlapBlocks()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void DiagonalHalfCellOverlapBlocks()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 1, 1) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void EdgeTouchingTilesDoNotBlock()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(2, 0, 1), P(0, 2, 1), P(2, 2, 1) });
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void OverlapRatioValues()
        {
            Assert.AreEqual(1f, BoardModel.OverlapRatio(new Vector2Int(0, 0), new Vector2Int(0, 0)), 0.0001f);
            Assert.AreEqual(0.5f, BoardModel.OverlapRatio(new Vector2Int(0, 0), new Vector2Int(1, 0)), 0.0001f);
            Assert.AreEqual(0.25f, BoardModel.OverlapRatio(new Vector2Int(0, 0), new Vector2Int(1, 1)), 0.0001f);
            Assert.AreEqual(0f, BoardModel.OverlapRatio(new Vector2Int(0, 0), new Vector2Int(2, 0)), 0.0001f);
        }

        [Test]
        public void ThresholdIsStrictlyGreaterThan()
        {
            var placements = new List<TilePlacement> { P(0, 0, 0), P(1, 1, 1) };
            Assert.IsTrue(new BoardModel(placements, 0.24f).Tiles[0].IsBlocked);
            Assert.IsFalse(new BoardModel(placements, 0.25f).Tiles[0].IsBlocked);
        }

        [Test]
        public void RemovingCoveringTileOpensLowerTile()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1) });
            Assert.IsTrue(board.Remove(board.Tiles[1]));
            Assert.IsFalse(board.Tiles[0].IsBlocked);
            Assert.AreEqual(1, board.RemainingCount);
        }

        [Test]
        public void TileStaysBlockedWhileAnyCoverRemains()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1), P(-1, 0, 1) });
            board.Remove(board.Tiles[1]);
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            board.Remove(board.Tiles[2]);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void RemoveTwiceReturnsFalse()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0) });
            Assert.IsTrue(board.Remove(board.Tiles[0]));
            Assert.IsFalse(board.Remove(board.Tiles[0]));
            Assert.IsTrue(board.IsEmpty);
        }

        [Test]
        public void FindTopOpenAtPicksHighestOpenLayer()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1) });
            var hit = board.FindTopOpenAt(new Vector2(0.5f, 0f));
            Assert.AreSame(board.Tiles[1], hit);
        }

        [Test]
        public void FindTopOpenAtSkipsBlockedTiles()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0), P(1, 0, 1) });
            var hit = board.FindTopOpenAt(new Vector2(-0.8f, 0f));
            Assert.IsNull(hit);
        }

        [Test]
        public void FindTopOpenAtMissesOutsidePoint()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0) });
            Assert.IsNull(board.FindTopOpenAt(new Vector2(1.5f, 0f)));
        }

        [Test]
        public void TestLevelHasExpectedOpenTilesAndCounts()
        {
            var placements = TestLevelLayout.CreatePlacements();
            var board = new BoardModel(placements);
            Assert.AreEqual(21, board.Tiles.Count);
            Assert.AreEqual(5, board.CountOpen());

            var perType = new int[TestLevelLayout.TypeCount];
            for (var i = 0; i < placements.Count; i++)
            {
                perType[placements[i].typeIndex]++;
            }

            foreach (var count in perType)
            {
                Assert.AreEqual(0, count % 3);
            }
        }
    }
}
