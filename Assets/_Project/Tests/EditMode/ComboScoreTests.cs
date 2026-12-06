using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ComboScoreTests
    {
        private static List<TilePlacement> Row(params int[] types)
        {
            var list = new List<TilePlacement>();
            for (var i = 0; i < types.Length; i++)
            {
                list.Add(new TilePlacement(new Vector2Int(i * 2, 0), 0, types[i]));
            }

            return list;
        }

        private static GameController Create(ScoreSettings settings, params int[] types)
        {
            return new GameController(new BoardModel(Row(types)), new TrayModel(), settings);
        }

        private static void Pick(GameController c, int from, int count)
        {
            for (var i = from; i < from + count; i++)
            {
                c.TryPick(c.Board.Tiles[i]);
            }
        }

        [Test]
        public void ComboIncrementsOnEachMatch()
        {
            var c = Create(null, 0, 0, 0, 1, 1, 1, 2);
            var values = new List<int>();
            c.ComboChanged += v => values.Add(v);
            Pick(c, 0, 6);
            CollectionAssert.AreEqual(new[] { 1, 2 }, values);
            Assert.AreEqual(2, c.Combo);
        }

        [Test]
        public void ComboResetsAfterWindowAndRaisesEvent()
        {
            var c = Create(null, 0, 0, 0, 1);
            var values = new List<int>();
            c.ComboChanged += v => values.Add(v);
            Pick(c, 0, 3);
            c.Tick(5.1f);
            Assert.AreEqual(1, c.Combo);
            c.Tick(0.2f);
            Assert.AreEqual(0, c.Combo);
            CollectionAssert.AreEqual(new[] { 1, 0 }, values);
            c.Tick(10f);
            Assert.AreEqual(2, values.Count);
        }

        [Test]
        public void MatchInsideWindowRestartsTimer()
        {
            var c = Create(null, 0, 0, 0, 1, 1, 1, 2);
            Pick(c, 0, 3);
            c.Tick(3f);
            Pick(c, 3, 3);
            Assert.AreEqual(2, c.Combo);
            Assert.AreEqual(5.2f, c.ComboTimeRemaining, 0.001f);
            c.Tick(3f);
            Assert.AreEqual(2, c.Combo);
        }

        [Test]
        public void ScoreFollowsFormula()
        {
            var c = Create(null, 0, 0, 0, 1, 1, 1, 2, 2, 2, 3);
            var gains = new List<int>();
            c.ScoreChanged += (t, g) => gains.Add(g);
            Pick(c, 0, 9);
            CollectionAssert.AreEqual(new[] { 30, 40, 50 }, gains);
            Assert.AreEqual(120, c.Score);
        }

        [Test]
        public void ComboBonusIsCapped()
        {
            var model = new ScoreModel(ScoreSettings.Default);
            Assert.AreEqual(30, model.CalculateMatchPoints(1));
            Assert.AreEqual(230, model.CalculateMatchPoints(21));
            Assert.AreEqual(230, model.CalculateMatchPoints(100));
        }

        [Test]
        public void WinAddsBonusAndOrdersEvents()
        {
            var c = Create(null, 0, 0, 0);
            var log = new List<string>();
            c.TilePicked += (t, i) => log.Add("pick");
            c.MatchMade += m => log.Add("match");
            c.ComboChanged += v => log.Add("combo");
            c.ScoreChanged += (t, g) => log.Add("score" + g);
            c.LevelWon += () => log.Add("won");
            Pick(c, 0, 3);
            CollectionAssert.AreEqual(
                new[] { "pick", "pick", "pick", "match", "combo", "score30", "score50", "won" }, log);
            Assert.AreEqual(80, c.Score);
        }

        [Test]
        public void LossRaisesLevelLostWithoutScore()
        {
            var c = Create(null, 0, 1, 2, 3, 4, 5, 6);
            var log = new List<string>();
            c.ScoreChanged += (t, g) => log.Add("score");
            c.LevelLost += () => log.Add("lost");
            Pick(c, 0, 7);
            CollectionAssert.AreEqual(new[] { "lost" }, log);
            Assert.AreEqual(0, c.Score);
        }

        [Test]
        public void TickDoesNothingAfterGameEnds()
        {
            var c = Create(null, 0, 0, 0);
            var events = 0;
            Pick(c, 0, 3);
            Assert.AreEqual(GameState.Won, c.State);
            c.ComboChanged += v => events++;
            c.Tick(100f);
            Assert.AreEqual(1, c.Combo);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void TimeRemaining01Values()
        {
            var c = Create(null, 0, 0, 0, 1);
            Assert.AreEqual(0f, c.ComboTimeRemaining01);
            Pick(c, 0, 3);
            Assert.AreEqual(1f, c.ComboTimeRemaining01, 0.001f);
            c.Tick(2f);
            Assert.AreEqual(1f - 2f / 5.2f, c.ComboTimeRemaining01, 0.001f);
            Assert.AreEqual(3.2f, c.ComboTimeRemaining, 0.001f);
            c.Tick(5f);
            Assert.AreEqual(0f, c.ComboTimeRemaining01);
            Assert.AreEqual(0f, c.ComboTimeRemaining);
        }

        [Test]
        public void DefaultConstructorUsesDefaultSettings()
        {
            var c = new GameController(new BoardModel(Row(0, 0, 0, 1)), new TrayModel());
            Pick(c, 0, 3);
            Assert.AreEqual(30, c.Score);
            Assert.AreEqual(5.2f, c.ComboTimeRemaining, 0.001f);
        }
    }
}
