using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class SaveDataTests
    {
        private const int Levels = 30;

        [SetUp]
        public void SetUp()
        {
            SaveData.ResetAll(Levels);
        }

        [TearDown]
        public void TearDown()
        {
            SaveData.ResetAll(Levels);
        }

        private static int TotalPower()
        {
            return SaveData.GetPower(0) + SaveData.GetPower(1) + SaveData.GetPower(2);
        }

        [Test]
        public void FreshSaveStartsAtLevelOneWithOneOfEachPowerUp()
        {
            Assert.AreEqual(1, SaveData.GetUnlocked(Levels));
            Assert.AreEqual(1, SaveData.GetPower(0));
            Assert.AreEqual(1, SaveData.GetPower(1));
            Assert.AreEqual(1, SaveData.GetPower(2));
            Assert.IsFalse(SaveData.IsCleared(0));
        }

        [Test]
        public void ClearingALevelUnlocksTheNextOne()
        {
            SaveData.Complete(0, 2, Levels);
            Assert.AreEqual(2, SaveData.GetUnlocked(Levels));
            Assert.IsTrue(SaveData.IsCleared(0));
            Assert.AreEqual(2, SaveData.GetStars(0));
        }

        [Test]
        public void ClearingWithZeroStarsStillCountsAsCleared()
        {
            SaveData.Complete(0, 0, Levels);
            Assert.IsTrue(SaveData.IsCleared(0));
            Assert.AreEqual(0, SaveData.GetStars(0));
            Assert.AreEqual(2, SaveData.GetUnlocked(Levels));
        }

        [Test]
        public void OrdinaryLevelsGrantNothingEvenWithThreeStars()
        {
            var before = TotalPower();
            for (var i = 0; i < 4; i++)
            {
                var granted = SaveData.Complete(i, 3, Levels);
                CollectionAssert.AreEqual(new[] { 0, 0, 0 }, granted);
            }

            Assert.AreEqual(before, TotalPower());
        }

        [Test]
        public void EveryFifthLevelGrantsOnePowerUpCyclingByKind()
        {
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, SaveData.Complete(4, 1, Levels));
            CollectionAssert.AreEqual(new[] { 0, 1, 0 }, SaveData.Complete(9, 1, Levels));
            CollectionAssert.AreEqual(new[] { 0, 0, 1 }, SaveData.Complete(14, 1, Levels));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, SaveData.Complete(19, 1, Levels));
            Assert.AreEqual(3, SaveData.GetPower(0));
            Assert.AreEqual(2, SaveData.GetPower(1));
            Assert.AreEqual(2, SaveData.GetPower(2));
        }

        [Test]
        public void ReplayingARewardLevelNeverGrantsAgain()
        {
            SaveData.Complete(4, 1, Levels);
            var after = TotalPower();
            var replay = SaveData.Complete(4, 3, Levels);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, replay);
            Assert.AreEqual(after, TotalPower());
        }

        [Test]
        public void ReplayNeverLowersStars()
        {
            SaveData.Complete(0, 2, Levels);
            SaveData.Complete(0, 1, Levels);
            Assert.AreEqual(2, SaveData.GetStars(0));
            SaveData.Complete(0, 3, Levels);
            Assert.AreEqual(3, SaveData.GetStars(0));
        }

        [Test]
        public void ReplayingOldLevelNeverLocksProgress()
        {
            SaveData.Complete(0, 1, Levels);
            SaveData.Complete(1, 1, Levels);
            SaveData.Complete(2, 1, Levels);
            Assert.AreEqual(4, SaveData.GetUnlocked(Levels));
            SaveData.Complete(0, 3, Levels);
            Assert.AreEqual(4, SaveData.GetUnlocked(Levels));
        }

        [Test]
        public void UnlockedNeverExceedsLevelCount()
        {
            SaveData.Complete(Levels - 1, 3, Levels);
            Assert.AreEqual(Levels, SaveData.GetUnlocked(Levels));
        }

        [Test]
        public void SpentPowerUpsStaySpent()
        {
            SaveData.SetPower(0, 1);
            Assert.AreEqual(1, SaveData.GetPower(0));
            SaveData.SetPower(0, 0);
            Assert.AreEqual(0, SaveData.GetPower(0));
            SaveData.SetPower(0, -3);
            Assert.AreEqual(0, SaveData.GetPower(0));
        }

        [Test]
        public void TotalStarsAddsBestResults()
        {
            SaveData.Complete(0, 3, Levels);
            SaveData.Complete(1, 2, Levels);
            SaveData.Complete(2, 1, Levels);
            Assert.AreEqual(6, SaveData.TotalStars(Levels));
        }
    }
}
