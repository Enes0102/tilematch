using System;
using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class PowerUpTests
    {
        private static GameController Create(List<TilePlacement> placements)
        {
            return new GameController(new BoardModel(placements), new TrayModel());
        }

        private static List<TilePlacement> Row(params int[] types)
        {
            var list = new List<TilePlacement>();
            for (var i = 0; i < types.Length; i++)
            {
                list.Add(new TilePlacement(new Vector2Int(i * 2, 0), 0, types[i]));
            }

            return list;
        }

        [Test]
        public void UndoReturnsLastTileToBoard()
        {
            var controller = Create(Row(0, 1, 2));
            var tile = controller.Board.Tiles[1];
            controller.TryPick(tile);
            Assert.IsTrue(controller.CanUndo);

            var undone = controller.TryUndo();
            Assert.AreSame(tile, undone);
            Assert.IsFalse(tile.IsRemoved);
            Assert.AreEqual(0, controller.Tray.Count);
            Assert.AreEqual(3, controller.Board.RemainingCount);
            Assert.IsFalse(controller.CanUndo);
        }

        [Test]
        public void UndoRestoresBlockedStateOfTilesBelow()
        {
            var placements = new List<TilePlacement>
            {
                new TilePlacement(Vector2Int.zero, 0, 0),
                new TilePlacement(new Vector2Int(1, 0), 1, 1)
            };
            var controller = Create(placements);
            var lower = controller.Board.Tiles[0];
            Assert.IsTrue(lower.IsBlocked);
            controller.TryPick(controller.Board.Tiles[1]);
            Assert.IsFalse(lower.IsBlocked);
            controller.TryUndo();
            Assert.IsTrue(lower.IsBlocked);
        }

        [Test]
        public void UndoSkipsMatchedTilesAndTakesLatestTrayTile()
        {
            var controller = Create(Row(0, 0, 1, 0));
            var tiles = controller.Board.Tiles;
            controller.TryPick(tiles[0]);
            controller.TryPick(tiles[1]);
            controller.TryPick(tiles[2]);
            controller.TryPick(tiles[3]);
            Assert.AreEqual(1, controller.Tray.Count);

            var undone = controller.TryUndo();
            Assert.AreSame(tiles[2], undone);
            Assert.AreEqual(0, controller.Tray.Count);
            Assert.IsFalse(controller.CanUndo);
        }

        [Test]
        public void UndoWithoutPicksDoesNothing()
        {
            var controller = Create(Row(0, 1, 2));
            Assert.IsFalse(controller.CanUndo);
            Assert.IsNull(controller.TryUndo());
        }

        [Test]
        public void ShuffleKeepsTypeCountsAndPositions()
        {
            var controller = Create(Row(0, 0, 0, 1, 1, 1, 2, 2, 2));
            var tiles = controller.Board.Tiles;
            var before = new int[3];
            var positions = new List<Vector2Int>();
            for (var i = 0; i < tiles.Count; i++)
            {
                before[tiles[i].TypeIndex]++;
                positions.Add(tiles[i].Position);
            }

            Assert.IsTrue(controller.TryShuffle(new System.Random(7)));

            var after = new int[3];
            for (var i = 0; i < tiles.Count; i++)
            {
                after[tiles[i].TypeIndex]++;
                Assert.AreEqual(positions[i], tiles[i].Position);
            }

            CollectionAssert.AreEqual(before, after);
        }

        [Test]
        public void ShuffleActuallyChangesTheLayout()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var controller = Create(Row(0, 1, 2, 0, 1, 2));
                var tiles = controller.Board.Tiles;
                var before = new List<int>();
                for (var i = 0; i < tiles.Count; i++)
                {
                    before.Add(tiles[i].TypeIndex);
                }

                controller.TryShuffle(new System.Random(seed));
                var changed = false;
                for (var i = 0; i < tiles.Count; i++)
                {
                    changed |= tiles[i].TypeIndex != before[i];
                }

                Assert.IsTrue(changed, "seed " + seed);
            }
        }

        [Test]
        public void ShuffleIgnoresRemovedTilesAndNeedsTwoTypes()
        {
            var controller = Create(Row(0, 0, 0));
            Assert.IsFalse(controller.CanShuffle);
            Assert.IsFalse(controller.TryShuffle(new System.Random(1)));

            var mixed = Create(Row(0, 1, 2));
            mixed.TryPick(mixed.Board.Tiles[0]);
            Assert.IsTrue(mixed.CanShuffle);
            mixed.TryShuffle(new System.Random(1));
            Assert.IsTrue(mixed.Board.Tiles[0].IsRemoved);
        }

        [Test]
        public void MagicPrefersTypeAlreadyInTray()
        {
            var controller = Create(Row(0, 1, 1, 0, 0, 1));
            controller.TryPick(controller.Board.Tiles[1]);
            Assert.IsTrue(controller.TryFindMagicType(out var type));
            Assert.AreEqual(1, type);
        }

        [Test]
        public void MagicCompletesAMatch()
        {
            var controller = Create(Row(3, 3, 3, 4, 4, 4));
            Assert.IsTrue(controller.TryFindMagicType(out var type));
            var matches = 0;
            controller.MatchMade += m => matches++;
            while (controller.Tray.CountOfType(type) > 0 || matches == 0)
            {
                var tile = controller.FindOpenTile(type);
                Assert.IsNotNull(tile);
                controller.TryPick(tile);
            }

            Assert.AreEqual(1, matches);
            Assert.AreEqual(0, controller.Tray.Count);
        }

        [Test]
        public void MagicUnavailableWhenNoTypeIsReachable()
        {
            var placements = new List<TilePlacement>();
            for (var i = 0; i < 3; i++)
            {
                placements.Add(new TilePlacement(new Vector2Int(i * 2, 0), 0, i));
                placements.Add(new TilePlacement(new Vector2Int(i * 2, 0), 1, i + 3));
            }

            var controller = Create(placements);
            Assert.IsFalse(controller.TryFindMagicType(out _));
        }

        [Test]
        public void PowerUpsAreUnavailableAfterTheGameEnds()
        {
            var controller = Create(Row(0, 0, 0));
            var tiles = controller.Board.Tiles;
            controller.TryPick(tiles[0]);
            controller.TryPick(tiles[1]);
            controller.TryPick(tiles[2]);
            Assert.AreEqual(GameState.Won, controller.State);
            Assert.IsFalse(controller.CanUndo);
            Assert.IsFalse(controller.CanShuffle);
            Assert.IsFalse(controller.TryFindMagicType(out _));
        }
    }
}
