using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class CoinStreakTests
    {
        private const int Levels = 30;

        // A run of consecutive days, as yyyyMMdd numbers.
        private static int Day(int offset)
        {
            return SaveData.TodayKey(new DateTime(2026, 3, 1).AddDays(offset));
        }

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

        // ---- Coins ----

        [Test]
        public void NewPlayersStartWithSomeCoins()
        {
            Assert.AreEqual(CoinSettings.StartingCoins, SaveData.GetCoins());
        }

        [Test]
        public void AddingCoinsRaisesTheBalanceAndNegativeAmountsDoNothing()
        {
            SaveData.AddCoins(25);
            Assert.AreEqual(CoinSettings.StartingCoins + 25, SaveData.GetCoins());
            SaveData.AddCoins(-10);
            SaveData.AddCoins(0);
            Assert.AreEqual(CoinSettings.StartingCoins + 25, SaveData.GetCoins());
        }

        [Test]
        public void SpendingTakesTheCoinsOff()
        {
            Assert.IsTrue(SaveData.TrySpendCoins(30));
            Assert.AreEqual(CoinSettings.StartingCoins - 30, SaveData.GetCoins());
        }

        [Test]
        public void SpendingMoreThanTheBalanceFailsAndChangesNothing()
        {
            Assert.IsFalse(SaveData.TrySpendCoins(CoinSettings.StartingCoins + 1));
            Assert.AreEqual(CoinSettings.StartingCoins, SaveData.GetCoins());
        }

        [Test]
        public void SpendingTheWholeBalanceLeavesZero()
        {
            Assert.IsTrue(SaveData.TrySpendCoins(CoinSettings.StartingCoins));
            Assert.AreEqual(0, SaveData.GetCoins());
            Assert.IsFalse(SaveData.TrySpendCoins(1));
            Assert.AreEqual(0, SaveData.GetCoins());
        }

        [Test]
        public void NegativePricesAreRefused()
        {
            Assert.IsFalse(SaveData.TrySpendCoins(-5));
            Assert.AreEqual(CoinSettings.StartingCoins, SaveData.GetCoins());
        }

        [Test]
        public void ClearingLevelsPaysByStarsAndHardLevelsPayDouble()
        {
            Assert.AreEqual(CoinSettings.FirstClearBase + CoinSettings.PerStar * 3, CoinSettings.LevelReward(3, true, false));
            Assert.AreEqual(CoinSettings.FirstClearBase + CoinSettings.PerStar, CoinSettings.LevelReward(1, true, false));
            Assert.AreEqual(CoinSettings.LevelReward(3, true, false) * CoinSettings.HardMultiplier, CoinSettings.LevelReward(3, true, true));
            Assert.AreEqual(CoinSettings.ReplayReward, CoinSettings.LevelReward(3, false, false));
            Assert.AreEqual(CoinSettings.ReplayReward * CoinSettings.HardMultiplier, CoinSettings.LevelReward(3, false, true));
        }

        [Test]
        public void StarCountIsClampedWhenPaying()
        {
            Assert.AreEqual(CoinSettings.LevelReward(3, true, false), CoinSettings.LevelReward(9, true, false));
            Assert.AreEqual(CoinSettings.LevelReward(0, true, false), CoinSettings.LevelReward(-4, true, false));
        }

        [Test]
        public void PricesAreAllPositiveAndTheCheapestIsReported()
        {
            var cheapest = int.MaxValue;
            for (var kind = 0; kind < SaveData.PowerKinds; kind++)
            {
                Assert.Greater(CoinSettings.PriceOf(kind), 0);
                cheapest = Math.Min(cheapest, CoinSettings.PriceOf(kind));
            }

            Assert.AreEqual(cheapest, CoinSettings.CheapestPrice);
        }

        // ---- Dates ----

        [Test]
        public void DayNumbersCountDaysAcrossMonthAndYearEnds()
        {
            Assert.AreEqual(1, SaveData.DayNumber(20260102) - SaveData.DayNumber(20260101));
            Assert.AreEqual(1, SaveData.DayNumber(20260201) - SaveData.DayNumber(20260131));
            Assert.AreEqual(1, SaveData.DayNumber(20270101) - SaveData.DayNumber(20261231));
            Assert.AreEqual(1, SaveData.DayNumber(20240301) - SaveData.DayNumber(20240229));
        }

        [Test]
        public void ImpossibleDatesGiveMinusOne()
        {
            Assert.AreEqual(-1, SaveData.DayNumber(20261345));
            Assert.AreEqual(-1, SaveData.DayNumber(0));
        }

        [Test]
        public void TodayKeyIsYearMonthDay()
        {
            Assert.AreEqual(20260307, SaveData.TodayKey(new DateTime(2026, 3, 7)));
        }

        // ---- Streak ----

        [Test]
        public void TheFirstWinStartsTheStreakAtOne()
        {
            var result = SaveData.RegisterWin(Day(0));
            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.CountedToday);
            Assert.AreEqual(-1, result.RewardKind);
            Assert.AreEqual(1, SaveData.GetStreak(Day(0)));
            Assert.IsTrue(SaveData.WonToday(Day(0)));
        }

        [Test]
        public void AnotherWinTheSameDayDoesNotRaiseTheStreak()
        {
            SaveData.RegisterWin(Day(0));
            var again = SaveData.RegisterWin(Day(0));
            Assert.AreEqual(1, again.Count);
            Assert.IsFalse(again.CountedToday);
        }

        [Test]
        public void WinningOnConsecutiveDaysRaisesTheStreak()
        {
            for (var d = 0; d < 4; d++)
            {
                Assert.AreEqual(d + 1, SaveData.RegisterWin(Day(d)).Count);
            }

            Assert.AreEqual(4, SaveData.GetStreak(Day(3)));
        }

        [Test]
        public void SkippingADayStartsTheStreakOver()
        {
            SaveData.RegisterWin(Day(0));
            SaveData.RegisterWin(Day(1));
            var result = SaveData.RegisterWin(Day(3));
            Assert.AreEqual(1, result.Count);
            Assert.IsTrue(result.CountedToday);
        }

        [Test]
        public void TheStreakShowsAsLostAfterAWholeDayIsSkipped()
        {
            SaveData.RegisterWin(Day(0));
            SaveData.RegisterWin(Day(1));
            Assert.AreEqual(2, SaveData.GetStreak(Day(1)));
            Assert.AreEqual(2, SaveData.GetStreak(Day(2)), "still alive until the day is over");
            Assert.AreEqual(0, SaveData.GetStreak(Day(3)));
            Assert.IsFalse(SaveData.WonToday(Day(2)));
        }

        [Test]
        public void AClockSetBackChangesNothing()
        {
            SaveData.RegisterWin(Day(5));
            SaveData.RegisterWin(Day(6));
            var result = SaveData.RegisterWin(Day(2));
            Assert.AreEqual(2, result.Count);
            Assert.IsFalse(result.CountedToday);
            Assert.AreEqual(2, SaveData.GetStreak(Day(6)));
        }

        [Test]
        public void EveryFifthDayGrantsOneRandomPowerUpOnce()
        {
            var before = TotalPower();
            for (var d = 0; d < 4; d++)
            {
                Assert.AreEqual(-1, SaveData.RegisterWin(Day(d)).RewardKind);
            }

            Assert.AreEqual(before, TotalPower());
            var fifth = SaveData.RegisterWin(Day(4));
            Assert.AreEqual(5, fifth.Count);
            Assert.GreaterOrEqual(fifth.RewardKind, 0);
            Assert.Less(fifth.RewardKind, SaveData.PowerKinds);
            Assert.AreEqual(before + 1, TotalPower());

            // Winning again the same day gives nothing more.
            Assert.AreEqual(-1, SaveData.RegisterWin(Day(4)).RewardKind);
            Assert.AreEqual(before + 1, TotalPower());
        }

        [Test]
        public void TheTenthDayGrantsTheNextReward()
        {
            var before = TotalPower();
            for (var d = 0; d < 10; d++)
            {
                SaveData.RegisterWin(Day(d));
            }

            Assert.AreEqual(before + 2, TotalPower());
        }

        [Test]
        public void AfterAStreakIsLostTheFifthDayPaysAgain()
        {
            for (var d = 0; d < 5; d++)
            {
                SaveData.RegisterWin(Day(d));
            }

            var before = TotalPower();
            // A gap, then a new streak that reaches five days again: the reward must come again.
            for (var d = 0; d < 5; d++)
            {
                SaveData.RegisterWin(Day(20 + d));
            }

            Assert.AreEqual(before + 1, TotalPower());
        }

        [Test]
        public void TheRewardKindOnlyDependsOnTheDates()
        {
            var first = new int[2];
            for (var round = 0; round < 2; round++)
            {
                SaveData.ResetAll(Levels);
                var kind = -1;
                for (var d = 0; d < 5; d++)
                {
                    var r = SaveData.RegisterWin(Day(d));
                    if (r.RewardKind >= 0)
                    {
                        kind = r.RewardKind;
                    }
                }

                first[round] = kind;
            }

            Assert.AreEqual(first[0], first[1]);
        }

        // ---- Daily level ----

        [Test]
        public void TheDailyLevelIsNotClearedAtFirst()
        {
            Assert.IsFalse(SaveData.IsDailyCleared(Day(0)));
            Assert.AreEqual(0, SaveData.GetDailyStars(Day(0)));
        }

        [Test]
        public void ClearingTheDailyLevelGrantsTwoPowerUpsOnce()
        {
            var before = TotalPower();
            var granted = SaveData.CompleteDaily(Day(0), 2);
            var count = 0;
            foreach (var g in granted)
            {
                count += g;
            }

            Assert.AreEqual(2, count);
            Assert.AreEqual(before + 2, TotalPower());
            Assert.IsTrue(SaveData.IsDailyCleared(Day(0)));
            Assert.AreEqual(2, SaveData.GetDailyStars(Day(0)));

            var again = SaveData.CompleteDaily(Day(0), 3);
            Assert.AreEqual(0, again[0] + again[1] + again[2]);
            Assert.AreEqual(before + 2, TotalPower());
            Assert.AreEqual(2, SaveData.GetDailyStars(Day(0)), "the first clear's stars stay");
        }

        [Test]
        public void TheDailyLevelCanBeClearedAgainTheNextDay()
        {
            SaveData.CompleteDaily(Day(0), 1);
            Assert.IsFalse(SaveData.IsDailyCleared(Day(1)));
            var before = TotalPower();
            SaveData.CompleteDaily(Day(1), 3);
            Assert.AreEqual(before + 2, TotalPower());
            Assert.IsTrue(SaveData.IsDailyCleared(Day(1)));
        }

        [Test]
        public void TheDailyRewardKindsOnlyDependOnTheDate()
        {
            var a = SaveData.CompleteDaily(Day(7), 1);
            SaveData.ResetAll(Levels);
            var b = SaveData.CompleteDaily(Day(7), 1);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void ResetAllClearsCoinsStreakAndDaily()
        {
            SaveData.AddCoins(500);
            SaveData.RegisterWin(Day(0));
            SaveData.CompleteDaily(Day(0), 3);
            SaveData.ResetAll(Levels);
            Assert.AreEqual(CoinSettings.StartingCoins, SaveData.GetCoins());
            Assert.AreEqual(0, SaveData.GetStreak(Day(0)));
            Assert.IsFalse(SaveData.IsDailyCleared(Day(0)));
        }
    }
}
