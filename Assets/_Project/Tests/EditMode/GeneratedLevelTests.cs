using System.Collections.Generic;
using System.Linq;
using Game.Board;
using Game.Level;
using Game.Tray;
using NUnit.Framework;

namespace Game.Tests
{
    public class GeneratedLevelTests
    {
        private static IEnumerable<int> Indices()
        {
            for (var i = 0; i < LevelPresets.Count; i++)
            {
                yield return i;
            }
        }

        [Test]
        public void EveryTypeCountIsMultipleOfThree([ValueSource(nameof(Indices))] int index)
        {
            var settings = LevelPresets.Get(index);
            var level = LevelGenerator.Generate(settings);
            Assert.AreEqual(settings.tileCount, level.Placements.Count);
            var perType = new int[settings.typeCount];
            foreach (var p in level.Placements)
            {
                perType[p.typeIndex]++;
            }

            foreach (var count in perType)
            {
                Assert.Greater(count, 0);
                Assert.AreEqual(0, count % 3);
            }
        }

        [Test]
        public void SolutionReplaysWithBoardAndTrayWithinCapacity([ValueSource(nameof(Indices))] int index)
        {
            var level = LevelGenerator.Generate(LevelPresets.Get(index));
            var board = new BoardModel(level.Placements);
            var tray = new TrayModel();
            var peak = 0;
            foreach (var id in level.SolutionOrder)
            {
                var tile = board.Tiles[id];
                Assert.IsFalse(tile.IsBlocked);
                Assert.IsFalse(tray.IsFull);
                tray.Add(tile);
                peak = System.Math.Max(peak, tray.Count);
                Assert.IsTrue(board.Remove(tile));
            }

            Assert.IsTrue(board.IsEmpty);
            Assert.AreEqual(0, tray.Count);
            Assert.LessOrEqual(peak, 7);
            Assert.AreEqual(peak, level.MaxTrayUsage);
        }

        [Test]
        public void IndependentSolverFindsSolution([ValueSource(nameof(Indices))] int index)
        {
            var level = LevelGenerator.Generate(LevelPresets.Get(index));
            var report = LevelValidator.Validate(level.Placements);
            Assert.IsTrue(report.MultiplesOfThree);
            Assert.IsTrue(report.Solvable);
            Assert.LessOrEqual(report.PeakTray, 7);
        }

        [Test]
        public void BoardFitsInsideBox([ValueSource(nameof(Indices))] int index)
        {
            var settings = LevelPresets.Get(index);
            var level = LevelGenerator.Generate(settings);
            Assert.LessOrEqual(level.WidthUnits, LevelGenerator.MaxBoardWidthUnits);
            Assert.LessOrEqual(level.HeightUnits, LevelGenerator.MaxBoardHeightUnits);
            Assert.LessOrEqual(level.WidthUnits, settings.widthUnits);
            Assert.LessOrEqual(level.HeightUnits, settings.heightUnits);
            Assert.GreaterOrEqual(level.Placements.Min(p => p.position.x), 0);
            Assert.GreaterOrEqual(level.Placements.Min(p => p.position.y), 0);
        }

        [Test]
        public void LayerCountMatchesSettings([ValueSource(nameof(Indices))] int index)
        {
            var settings = LevelPresets.Get(index);
            var level = LevelGenerator.Generate(settings);
            Assert.AreEqual(settings.layerCount, level.Placements.Max(p => p.layer) + 1);
            Assert.Greater(level.InitialOpen, 2);
        }

        [Test]
        public void SameSeedGivesSameLevel([ValueSource(nameof(Indices))] int index)
        {
            var settings = LevelPresets.Get(index);
            var a = LevelGenerator.Generate(settings);
            var b = LevelGenerator.Generate(settings);
            CollectionAssert.AreEqual(a.Placements, b.Placements);
            CollectionAssert.AreEqual(a.SolutionOrder, b.SolutionOrder);
        }

        [Test]
        public void DifferentSeedGivesDifferentLevel()
        {
            var settings = LevelPresets.Get(3);
            var a = LevelGenerator.Generate(settings);
            settings.seed += 1;
            var b = LevelGenerator.Generate(settings);
            CollectionAssert.AreNotEqual(a.Placements, b.Placements);
        }

        [Test]
        public void NoTileIsHiddenBehindAnother([ValueSource(nameof(Indices))] int index)
        {
            var level = LevelGenerator.Generate(LevelPresets.Get(index));
            var all = level.Placements.Select(p => (p.position, p.layer)).ToList();
            foreach (var p in level.Placements)
            {
                Assert.GreaterOrEqual(LevelGenerator.VisibleSamples(p.position, p.layer, all), LevelGenerator.MinVisibleSamples,
                    "tile at " + p.position + " layer " + p.layer + " is mostly covered");
            }

            foreach (var a in level.Placements)
            {
                foreach (var b in level.Placements)
                {
                    if (a.layer != b.layer)
                    {
                        Assert.AreNotEqual(a.position, b.position, "two tiles share one position on layers " + a.layer + " and " + b.layer);
                    }
                }
            }
        }

        [Test]
        public void NoOverlapOnSameLayer([ValueSource(nameof(Indices))] int index)
        {
            var level = LevelGenerator.Generate(LevelPresets.Get(index));
            var seen = new HashSet<(int, int, int)>();
            foreach (var p in level.Placements)
            {
                Assert.IsTrue(seen.Add((p.position.x, p.position.y, p.layer)));
            }

            foreach (var group in level.Placements.GroupBy(p => p.layer))
            {
                var list = group.ToList();
                for (var i = 0; i < list.Count; i++)
                {
                    for (var j = i + 1; j < list.Count; j++)
                    {
                        Assert.AreEqual(0f, BoardModel.OverlapRatio(list[i].position, list[j].position));
                    }
                }
            }
        }
    }
}
