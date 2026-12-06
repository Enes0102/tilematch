using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Level;
using Game.Tray;
using NUnit.Framework;

namespace Game.Tests
{
    public class DailyLevelTests
    {
        // Forty days spread over a year and a bit, as yyyyMMdd numbers.
        private static IEnumerable<int> Days()
        {
            var start = new System.DateTime(2026, 1, 1);
            for (var i = 0; i < 40; i++)
            {
                yield return SaveData.TodayKey(start.AddDays(i * 9));
            }
        }

        [Test]
        public void MixingDatesGivesDifferentNonNegativeNumbers()
        {
            var seen = new HashSet<int>();
            foreach (var day in Days())
            {
                var mixed = DailyLevel.Mix(day);
                Assert.GreaterOrEqual(mixed, 0);
                seen.Add(mixed);
            }

            Assert.AreEqual(40, seen.Count);
        }

        [Test]
        public void SettingsStayInTheHardRange([ValueSource(nameof(Days))] int day)
        {
            var s = DailyLevel.SettingsFor(day);
            Assert.AreEqual(0, s.tileCount % 3);
            Assert.GreaterOrEqual(s.tileCount, 144);
            Assert.LessOrEqual(s.tileCount, 159);
            Assert.GreaterOrEqual(s.typeCount, 13);
            Assert.LessOrEqual(s.typeCount, 15);
            Assert.LessOrEqual(s.typeCount, s.tileCount / 3);
            Assert.GreaterOrEqual(s.layerCount, 9);
            Assert.LessOrEqual(s.layerCount, 10);
            Assert.Greater(s.hiddenShare, 0f);
            Assert.Greater(s.iceShare, 0f);
        }

        [Test]
        public void SettingsAreTheSameForTheSameDay([ValueSource(nameof(Days))] int day)
        {
            Assert.AreEqual(DailyLevel.SettingsFor(day), DailyLevel.SettingsFor(day));
        }

        [Test]
        public void TheLevelIsSolvableAndFitsTheScreen([ValueSource(nameof(Days))] int day)
        {
            var level = DailyLevel.Create(day, out var used);
            Assert.AreEqual(used.tileCount, level.Placements.Count);
            Assert.AreEqual(0, level.Placements.Count % 3);
            var report = LevelValidator.Validate(level.Placements);
            Assert.IsTrue(report.MultiplesOfThree);
            Assert.IsTrue(report.Solvable, "day " + day);
            Assert.IsTrue(report.FitsScreen);
            Assert.LessOrEqual(report.PeakTray, LevelGenerator.TrayCapacity);
        }

        [Test]
        public void TheSolutionReplaysOnTheBoardAndTray([ValueSource(nameof(Days))] int day)
        {
            var level = DailyLevel.Create(day);
            var board = new BoardModel(level.Placements);
            var tray = new TrayModel();
            foreach (var id in level.SolutionOrder)
            {
                var tile = board.Tiles[id];
                Assert.IsFalse(tile.IsBlocked, "day " + day);
                Assert.IsFalse(tray.IsFull);
                tray.Add(tile);
                Assert.IsTrue(board.Remove(tile));
            }

            Assert.IsTrue(board.IsEmpty);
            Assert.AreEqual(0, tray.Count);
        }

        [Test]
        public void TheDailyLevelUsesHiddenAndIceTiles([ValueSource(nameof(Days))] int day)
        {
            var level = DailyLevel.Create(day);
            var hidden = 0;
            var ice = 0;
            foreach (var p in level.Placements)
            {
                hidden += p.kind == TileKind.Hidden ? 1 : 0;
                ice += p.kind == TileKind.Ice ? 1 : 0;
            }

            Assert.Greater(hidden, 0);
            Assert.Greater(ice, 0);
        }

        [Test]
        public void GeneratingTheSameDayTwiceGivesTheSameLevel([ValueSource(nameof(Days))] int day)
        {
            var a = DailyLevel.Create(day);
            var b = DailyLevel.Create(day);
            Assert.AreEqual(a.Placements.Count, b.Placements.Count);
            for (var i = 0; i < a.Placements.Count; i++)
            {
                Assert.AreEqual(a.Placements[i].position, b.Placements[i].position, "tile " + i);
                Assert.AreEqual(a.Placements[i].layer, b.Placements[i].layer);
                Assert.AreEqual(a.Placements[i].typeIndex, b.Placements[i].typeIndex);
                Assert.AreEqual(a.Placements[i].kind, b.Placements[i].kind);
            }

            CollectionAssert.AreEqual(a.SolutionOrder, b.SolutionOrder);
        }

        [Test]
        public void DifferentDaysGiveDifferentLevels()
        {
            var a = DailyLevel.Create(20260301);
            var b = DailyLevel.Create(20260302);
            var same = a.Placements.Count == b.Placements.Count;
            if (same)
            {
                same = false;
                for (var i = 0; i < a.Placements.Count; i++)
                {
                    if (a.Placements[i].position != b.Placements[i].position || a.Placements[i].typeIndex != b.Placements[i].typeIndex)
                    {
                        same = false;
                        goto done;
                    }

                    same = true;
                }
            }

        done:
            Assert.IsFalse(same);
        }

        [Test]
        public void ARuntimeLevelDataCarriesThePlacements()
        {
            var level = DailyLevel.Create(20260301);
            var data = LevelData.Create(null, level.Placements, 123);
            Assert.AreEqual(level.Placements.Count, data.Placements.Count);
            Assert.AreEqual(123, data.TargetScore);
            Assert.IsNull(data.TileSet);
            UnityEngine.Object.DestroyImmediate(data);
        }
    }
}
