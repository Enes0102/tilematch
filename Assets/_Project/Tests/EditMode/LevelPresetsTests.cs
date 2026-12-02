using Game.Level;
using NUnit.Framework;

namespace Game.Tests
{
    public class LevelPresetsTests
    {
        [Test]
        public void EveryFifthLevelIsHard()
        {
            for (var i = 0; i < LevelPresets.Count; i++)
            {
                Assert.AreEqual((i + 1) % 5 == 0, LevelPresets.IsHard(i), "level " + (i + 1));
            }
        }

        [Test]
        public void HardLevelsAreTheBiggestOfTheirBlock()
        {
            for (var hard = 4; hard < LevelPresets.Count; hard += 5)
            {
                var hardTiles = LevelPresets.Get(hard).tileCount;
                for (var i = hard - 4; i < hard; i++)
                {
                    Assert.Greater(hardTiles, LevelPresets.Get(i).tileCount, "level " + (hard + 1) + " vs " + (i + 1));
                }
            }
        }

        [Test]
        public void NegativeIndexIsNeverHard()
        {
            Assert.IsFalse(LevelPresets.IsHard(-1));
        }
    }
}
