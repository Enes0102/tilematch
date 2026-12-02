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
    public class GameControllerEdgeTests
    {
        private static GameController Create(params int[] types)
        {
            var list = new List<TilePlacement>();
            for (var i = 0; i < types.Length; i++)
            {
                list.Add(new TilePlacement(new Vector2Int(i * 2, 0), 0, types[i]));
            }

            return new GameController(new BoardModel(list), new TrayModel());
        }

        [Test]
        public void ConstructorRejectsNulls()
        {
            Assert.Throws<ArgumentNullException>(() => new GameController(null, new TrayModel()));
            Assert.Throws<ArgumentNullException>(() => new GameController(new BoardModel(new List<TilePlacement>()), null));
        }

        [Test]
        public void NullPickIsRejected()
        {
            var controller = Create(0, 0, 0);
            Assert.IsFalse(controller.TryPick(null));
            Assert.AreEqual(GameState.Playing, controller.State);
        }

        [Test]
        public void SixOfOneTypeWinsAfterTwoMatches()
        {
            var controller = Create(0, 0, 0, 0, 0, 0);
            var matches = 0;
            var won = 0;
            controller.MatchMade += m => matches++;
            controller.LevelWon += () => won++;
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.AreEqual(2, matches);
            Assert.AreEqual(1, won);
            Assert.AreEqual(GameState.Won, controller.State);
        }

        [Test]
        public void EventsFireInPickMatchWonOrder()
        {
            var controller = Create(0, 0, 0);
            var order = new List<string>();
            controller.TilePicked += (t, i) => order.Add("picked");
            controller.MatchMade += m => order.Add("match");
            controller.LevelWon += () => order.Add("won");
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            CollectionAssert.AreEqual(new[] { "picked", "picked", "picked", "match", "won" }, order);
        }

        [Test]
        public void PickingRemovedTileAfterWinIsRejected()
        {
            var controller = Create(0, 0, 0);
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.AreEqual(GameState.Won, controller.State);
            Assert.IsFalse(controller.TryPick(controller.Board.Tiles[0]));
        }

        [Test]
        public void LossStopsFurtherPicksAndRaisesLostOnce()
        {
            var controller = Create(0, 1, 2, 3, 4, 5, 6, 0, 1);
            var lost = 0;
            controller.LevelLost += () => lost++;
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            Assert.AreEqual(1, lost);
            Assert.AreEqual(GameState.Lost, controller.State);
            Assert.AreEqual(7, controller.Tray.Count);
            Assert.AreEqual(2, controller.Board.RemainingCount);
        }

        [Test]
        public void TrayIndexReportedMatchesTrayPosition()
        {
            var controller = Create(0, 1, 0);
            var indices = new List<int>();
            controller.TilePicked += (t, i) => indices.Add(i);
            foreach (var tile in controller.Board.Tiles)
            {
                controller.TryPick(tile);
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 1 }, indices);
            Assert.AreSame(controller.Board.Tiles[2], controller.Tray.Items[1]);
        }

        [Test]
        public void ReentrantPickOfSameTileFromEventIsRejected()
        {
            var controller = Create(0, 1, 2);
            var tile = controller.Board.Tiles[0];
            var second = true;
            controller.TilePicked += (t, i) => second = controller.TryPick(tile);
            controller.TryPick(tile);
            Assert.IsFalse(second);
            Assert.AreEqual(1, controller.Tray.Count);
        }

        [Test]
        public void MatchedTilesAreRemovedFromBoardAndTray()
        {
            var controller = Create(0, 0, 0, 1);
            IReadOnlyList<BoardTile> matched = null;
            controller.MatchMade += m => matched = m;
            for (var i = 0; i < 3; i++)
            {
                controller.TryPick(controller.Board.Tiles[i]);
            }

            Assert.IsNotNull(matched);
            foreach (var tile in matched)
            {
                Assert.IsTrue(tile.IsRemoved);
            }

            Assert.AreEqual(0, controller.Tray.Count);
            Assert.AreEqual(1, controller.Board.RemainingCount);
        }
    }
}
