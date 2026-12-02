using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class LevelAndSolutionTests
    {
        [Test]
        public void TestLevelTypeIndicesAreInRangeAndEveryTypeIsUsed()
        {
            var placements = TestLevelLayout.CreatePlacements();
            var used = new HashSet<int>();
            foreach (var p in placements)
            {
                Assert.GreaterOrEqual(p.typeIndex, 0);
                Assert.Less(p.typeIndex, TestLevelLayout.TypeCount);
                Assert.GreaterOrEqual(p.layer, 0);
                used.Add(p.typeIndex);
            }

            Assert.AreEqual(TestLevelLayout.TypeCount, used.Count);
        }

        [Test]
        public void TestLevelTotalAndPerTypeCountsAreMultiplesOfThree()
        {
            var placements = TestLevelLayout.CreatePlacements();
            Assert.AreEqual(0, placements.Count % 3);
            var perType = new int[TestLevelLayout.TypeCount];
            foreach (var p in placements)
            {
                perType[p.typeIndex]++;
            }

            for (var t = 0; t < perType.Length; t++)
            {
                Assert.AreEqual(0, perType[t] % 3, "type " + t);
                Assert.Greater(perType[t], 0, "type " + t);
            }
        }

        [Test]
        public void TestLevelHasNoDuplicatePositionOnSameLayer()
        {
            var seen = new HashSet<(int, int, int)>();
            foreach (var p in TestLevelLayout.CreatePlacements())
            {
                Assert.IsTrue(seen.Add((p.position.x, p.position.y, p.layer)), "duplicate at " + p.position + " layer " + p.layer);
            }
        }

        [Test]
        public void CreatePlacementsReturnsIndependentLists()
        {
            var a = TestLevelLayout.CreatePlacements();
            var b = TestLevelLayout.CreatePlacements();
            Assert.AreNotSame(a, b);
            a.Clear();
            Assert.AreEqual(21, b.Count);
        }

        [Test]
        public void TestLevelSolutionNeverExceedsTraySevenAndMatchesSevenTimes()
        {
            var solution = new[] { 11, 17, 18, 12, 0, 15, 4, 8, 19, 13, 1, 14, 2, 3, 7, 20, 16, 5, 6, 9, 10 };
            var controller = new GameController(new BoardModel(TestLevelLayout.CreatePlacements()), new TrayModel());
            var matches = 0;
            var peak = 0;
            controller.MatchMade += m => matches++;
            controller.TilePicked += (t, i) => peak = Mathf.Max(peak, controller.Tray.Count);
            foreach (var index in solution)
            {
                Assert.IsTrue(controller.TryPick(controller.Board.Tiles[index]));
                Assert.LessOrEqual(controller.Tray.Count, 7);
            }

            Assert.LessOrEqual(peak, 7);
            Assert.AreEqual(7, matches);
            Assert.AreEqual(GameState.Won, controller.State);
        }

        [Test]
        public void TestLevelIsSolvableByExhaustiveSearch()
        {
            var placements = TestLevelLayout.CreatePlacements();
            var count = placements.Count;
            var blockers = new int[count];
            for (var i = 0; i < count; i++)
            {
                for (var j = 0; j < count; j++)
                {
                    if (placements[j].layer > placements[i].layer &&
                        BoardModel.OverlapRatio(placements[i].position, placements[j].position) > BoardModel.DefaultOverlapThreshold)
                    {
                        blockers[i] |= 1 << j;
                    }
                }
            }

            var dead = new HashSet<int>();
            var full = (1 << count) - 1;
            Assert.IsTrue(Search(0, full, placements, blockers, dead));
        }

        private static bool Search(int removed, int full, List<TilePlacement> placements, int[] blockers, HashSet<int> dead)
        {
            if (removed == full)
            {
                return true;
            }

            if (dead.Contains(removed))
            {
                return false;
            }

            var perType = new int[TestLevelLayout.TypeCount];
            for (var i = 0; i < placements.Count; i++)
            {
                if ((removed & (1 << i)) != 0)
                {
                    perType[placements[i].typeIndex]++;
                }
            }

            var trayCount = 0;
            for (var t = 0; t < perType.Length; t++)
            {
                trayCount += perType[t] % 3;
            }

            if (trayCount >= TrayModel.DefaultCapacity)
            {
                dead.Add(removed);
                return false;
            }

            for (var i = 0; i < placements.Count; i++)
            {
                if ((removed & (1 << i)) != 0 || (blockers[i] & ~removed) != 0)
                {
                    continue;
                }

                if (Search(removed | (1 << i), full, placements, blockers, dead))
                {
                    return true;
                }
            }

            dead.Add(removed);
            return false;
        }

        [Test]
        public void EmptyLevelDataIsSafe()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            try
            {
                Assert.IsTrue(level.TileSet == null);
                Assert.IsNotNull(level.Placements);
                Assert.AreEqual(0, level.Placements.Count);
                Assert.AreEqual(0, level.TargetScore);
            }
            finally
            {
                Object.DestroyImmediate(level);
            }
        }

        [Test]
        public void EmptyTileSetIsSafe()
        {
            var set = ScriptableObject.CreateInstance<TileSet>();
            try
            {
                Assert.AreEqual(0, set.Count);
                Assert.IsNotNull(set.Tiles);
                Assert.IsTrue(set.BaseSprite == null);
                Assert.Throws<System.ArgumentOutOfRangeException>(() => set.Get(0));
            }
            finally
            {
                Object.DestroyImmediate(set);
            }
        }

        [Test]
        public void EmptyTileDefinitionHasNoIdOrSprite()
        {
            var def = ScriptableObject.CreateInstance<TileDefinition>();
            try
            {
                Assert.IsTrue(string.IsNullOrEmpty(def.Id));
                Assert.IsTrue(def.Sprite == null);
            }
            finally
            {
                Object.DestroyImmediate(def);
            }
        }

        [Test]
        public void GameConfigDefaultsAreSane()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.Greater(config.FlyDuration, 0f);
                Assert.Greater(config.MatchPopDuration, 0f);
                Assert.Greater(config.ShiftDuration, 0f);
                Assert.Greater(config.MaxHalfCell, 0f);
                Assert.That(config.WidthUsage, Is.InRange(0.5f, 1f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
