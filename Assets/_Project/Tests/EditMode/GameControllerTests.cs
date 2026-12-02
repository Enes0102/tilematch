using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class GameControllerTests
    {
        private static readonly int[] TestLevelSolution = { 11, 17, 18, 12, 0, 15, 4, 8, 19, 13, 1, 14, 2, 3, 7, 20, 16, 5, 6, 9, 10 };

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
        public void PickingBlockedTileIsRejected()
        {
            var placements = new List<TilePlacement>
            {
                new TilePlacement(Vector2Int.zero, 0, 0),
                new TilePlacement(new Vector2Int(1, 0), 1, 0)
            };
            var controller = Create(placements);
            var picked = false;
            controller.TilePicked += (t, i) => picked = true;
            Assert.IsFalse(controller.TryPick(controller.Board.Tiles[0]));
            Assert.IsFalse(picked);
            Assert.AreEqual(0, controller.Tray.Count);
        }

        [Test]
        public void PickMovesTileToTrayAndRaisesEvent()
        {
            var controller = Create(Row(0, 1, 2));
            BoardTile pickedTile = null;
            var pickedIndex = -1;
            controller.TilePicked += (t, i) =>
            {
                pickedTile = t;
                pickedIndex = i;
            };

            var tile = controller.Board.Tiles[1];
            Assert.IsTrue(controller.TryPick(tile));
            Assert.AreSame(tile, pickedTile);
            Assert.AreEqual(0, pickedIndex);
            Assert.AreEqual(1, controller.Tray.Count);
            Assert.AreEqual(2, controller.Board.RemainingCount);
        }

        [Test]
        public void PickingSameTileTwiceFails()
        {
            var controller = Create(Row(0, 1, 2));
            var tile = controller.Board.Tiles[0];
            Assert.IsTrue(controller.TryPick(tile));
            Assert.IsFalse(controller.TryPick(tile));
        }

        [Test]
        public void ThirdMatchingTileRaisesMatchMade()
        {
            var controller = Create(Row(0, 0, 0, 1, 1, 1));
            IReadOnlyList<BoardTile> matched = null;
            controller.MatchMade += m => matched = m;
            controller.TryPick(controller.Board.Tiles[0]);
            controller.TryPick(controller.Board.Tiles[1]);
            Assert.IsNull(matched);
            controller.TryPick(controller.Board.Tiles[2]);
            Assert.IsNotNull(matched);
            Assert.AreEqual(3, matched.Count);
            Assert.AreEqual(0, controller.Tray.Count);
        }

        [Test]
        public void PickingOpensTilesBeforeEventsFire()
        {
            var placements = new List<TilePlacement>
            {
                new TilePlacement(Vector2Int.zero, 0, 0),
                new TilePlacement(new Vector2Int(1, 0), 1, 1)
            };
            var controller = Create(placements);
            var lowerBlockedDuringEvent = true;
            controller.TilePicked += (t, i) => lowerBlockedDuringEvent = controller.Board.Tiles[0].IsBlocked;
            controller.TryPick(controller.Board.Tiles[1]);
            Assert.IsFalse(lowerBlockedDuringEvent);
        }

        [Test]
        public void ClearingEverythingRaisesLevelWonOnce()
        {
            var controller = Create(Row(0, 0, 0));
            var won = 0;
            var lost = 0;
            controller.LevelWon += () => won++;
            controller.LevelLost += () => lost++;
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.AreEqual(1, won);
            Assert.AreEqual(0, lost);
            Assert.AreEqual(GameState.Won, controller.State);
        }

        [Test]
        public void BoardEmptyButTrayNotEmptyIsNotWin()
        {
            var controller = Create(Row(0, 1));
            var won = false;
            controller.LevelWon += () => won = true;
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.IsFalse(won);
            Assert.AreEqual(GameState.Playing, controller.State);
        }

        [Test]
        public void SevenDistinctTilesRaiseLevelLost()
        {
            var controller = Create(Row(0, 1, 2, 3, 4, 5, 6, 0));
            var lost = 0;
            controller.LevelLost += () => lost++;
            for (var i = 0; i < 7; i++)
            {
                controller.TryPick(controller.Board.Tiles[i]);
            }

            Assert.AreEqual(1, lost);
            Assert.AreEqual(GameState.Lost, controller.State);
            Assert.IsFalse(controller.TryPick(controller.Board.Tiles[7]));
        }

        [Test]
        public void SeventhTileCompletingTripleDoesNotLose()
        {
            var controller = Create(Row(0, 0, 1, 2, 3, 4, 0));
            var lost = false;
            controller.LevelLost += () => lost = true;
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.IsFalse(lost);
            Assert.AreEqual(GameState.Playing, controller.State);
            Assert.AreEqual(4, controller.Tray.Count);
        }

        [Test]
        public void TestLevelIsSolvableWithKnownOrder()
        {
            var controller = Create(TestLevelLayout.CreatePlacements());
            var won = false;
            controller.LevelWon += () => won = true;
            foreach (var index in TestLevelSolution)
            {
                var tile = controller.Board.Tiles[index];
                Assert.IsFalse(tile.IsBlocked, "tile " + index + " should be open");
                Assert.IsTrue(controller.TryPick(tile), "tile " + index);
            }

            Assert.IsTrue(won);
            Assert.IsTrue(controller.Board.IsEmpty);
            Assert.AreEqual(0, controller.Tray.Count);
        }
    }
}
