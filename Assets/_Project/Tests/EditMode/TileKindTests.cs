using System.Collections.Generic;
using Game.Board;
using Game.Level;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class TileKindTests
    {
        private static TilePlacement P(int x, int y, int layer, int type, TileKind kind = TileKind.Normal)
        {
            return new TilePlacement(new Vector2Int(x, y), layer, type, kind);
        }

        [Test]
        public void OldPlacementsAreNormalTiles()
        {
            Assert.AreEqual(TileKind.Normal, P(0, 0, 0, 0).kind);
            Assert.AreEqual(TileKind.Normal, new TilePlacement(Vector2Int.zero, 0, 0).kind);
        }

        [Test]
        public void IceTileIsFrozenAndBlockedAtStart()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0) });
            Assert.IsTrue(board.Tiles[0].IsFrozen);
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            Assert.IsFalse(board.Tiles[0].IsCovered);
            Assert.IsFalse(board.Tiles[1].IsBlocked);
            Assert.AreEqual(1, board.CountOpen());
        }

        [Test]
        public void IceThawsWhenANeighbourIsTaken()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0) });
            board.Remove(board.Tiles[1]);
            Assert.IsFalse(board.Tiles[0].IsFrozen);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void UndoingTheNeighbourFreezesTheIceAgain()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0) });
            board.Remove(board.Tiles[1]);
            board.Restore(board.Tiles[1]);
            Assert.IsTrue(board.Tiles[0].IsFrozen);
            Assert.IsTrue(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void IceTileWithoutNeighboursIsNeverFrozen()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Ice), P(10, 10, 0, 0) });
            Assert.IsFalse(board.Tiles[0].IsFrozen);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void TilesOnOtherLayersAreNotIceNeighbours()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 1, 0, TileKind.Ice), P(2, 0, 0, 0) });
            Assert.IsFalse(board.Tiles[0].IsFrozen);
        }

        [Test]
        public void CoveredIceTileStaysBlockedAfterItThaws()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0), P(0, 0, 1, 0) });
            board.Remove(board.Tiles[1]);
            Assert.IsFalse(board.Tiles[0].IsFrozen);
            Assert.IsTrue(board.Tiles[0].IsCovered);
            Assert.IsTrue(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void HiddenTileBlocksExactlyLikeANormalTile()
        {
            var board = new BoardModel(new List<TilePlacement> { P(0, 0, 0, 0, TileKind.Hidden), P(0, 0, 1, 0) });
            Assert.IsTrue(board.Tiles[0].IsBlocked);
            Assert.IsFalse(board.Tiles[0].IsFrozen);
            board.Remove(board.Tiles[1]);
            Assert.IsFalse(board.Tiles[0].IsBlocked);
        }

        [Test]
        public void SolverRespectsIce()
        {
            // Two ice tiles whose only neighbour is each other can never thaw, so three of one type are not solvable.
            var stuck = new List<TilePlacement>
            {
                P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0, TileKind.Ice), P(20, 20, 0, 0)
            };
            Assert.IsFalse(LevelSolver.TrySolve(stuck, 7, 100000, out _, out _));

            var free = new List<TilePlacement>
            {
                P(0, 0, 0, 0, TileKind.Ice), P(2, 0, 0, 0), P(20, 20, 0, 0)
            };
            Assert.IsTrue(LevelSolver.TrySolve(free, 7, 100000, out var order, out _));
            Assert.AreEqual(3, order.Count);
            Assert.AreNotEqual(0, order[0], "the frozen tile cannot be the first pick");
        }

        [Test]
        public void GeneratedLevelWithIceAndHiddenTilesIsSolvable()
        {
            var settings = new LevelSettings
            {
                seed = 77, tileCount = 90, typeCount = 9, layerCount = 6, shape = LevelShape.Random,
                widthUnits = 16, heightUnits = 20, layerDecay = 0.76f, shiftChance = 0.9f,
                hiddenShare = 0.3f, iceShare = 0.15f
            };
            var level = LevelGenerator.Generate(settings);
            var ice = 0;
            var hidden = 0;
            foreach (var p in level.Placements)
            {
                ice += p.kind == TileKind.Ice ? 1 : 0;
                hidden += p.kind == TileKind.Hidden ? 1 : 0;
            }

            Assert.Greater(ice, 0);
            Assert.Greater(hidden, 0);
            Assert.IsTrue(LevelSolver.TrySolve(level.Placements, LevelGenerator.TrayCapacity, 500000, out _, out _));
        }

        [Test]
        public void GeneratorWithoutSharesMakesOnlyNormalTiles()
        {
            var settings = new LevelSettings
            {
                seed = 12, tileCount = 45, typeCount = 5, layerCount = 4, shape = LevelShape.Rectangle,
                widthUnits = 14, heightUnits = 16, layerDecay = 0.7f, shiftChance = 0.8f
            };
            foreach (var p in LevelGenerator.Generate(settings).Placements)
            {
                Assert.AreEqual(TileKind.Normal, p.kind);
            }
        }

        [Test]
        public void SameSeedGivesSameKinds()
        {
            var settings = new LevelSettings
            {
                seed = 31, tileCount = 60, typeCount = 6, layerCount = 5, shape = LevelShape.Random,
                widthUnits = 16, heightUnits = 20, layerDecay = 0.76f, shiftChance = 0.9f,
                hiddenShare = 0.3f, iceShare = 0.15f
            };
            var a = LevelGenerator.Generate(settings).Placements;
            var b = LevelGenerator.Generate(settings).Placements;
            for (var i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].kind, b[i].kind, "tile " + i);
            }
        }

        [Test]
        public void MechanicPhasesFollowThePlan()
        {
            Assert.GreaterOrEqual(LevelPresets.Count, 200);
            for (var i = 100; i < 150; i++)
            {
                var s = LevelPresets.Get(i);
                Assert.Greater(s.hiddenShare, 0f, "level " + (i + 1));
                Assert.AreEqual(0f, s.iceShare, "level " + (i + 1));
            }

            for (var i = 150; i < 200; i++)
            {
                Assert.Greater(LevelPresets.Get(i).iceShare, 0f, "level " + (i + 1));
            }
        }
    }
}
