using System;
using Game.Audio;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ProfileStatsTests
    {
        private const int Levels = 30;

        private static int Day(int offset)
        {
            return SaveData.TodayKey(new DateTime(2026, 5, 1).AddDays(offset));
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

        // ---- Name and picture ----

        [Test]
        public void NewPlayersAreCalledPlayerWithTheFirstPicture()
        {
            Assert.AreEqual(SaveData.DefaultName, SaveData.GetProfileName());
            Assert.AreEqual(0, SaveData.GetAvatar());
        }

        [Test]
        public void NameIsSavedTrimmedAndShortened()
        {
            SaveData.SetProfileName("  Cannes035  ");
            Assert.AreEqual("Cannes035", SaveData.GetProfileName());

            SaveData.SetProfileName("AVeryLongPlayerNameIndeed");
            Assert.AreEqual(SaveData.NameMaxLength, SaveData.GetProfileName().Length);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("    ")]
        public void EmptyNamesFallBackToTheDefault(string raw)
        {
            SaveData.SetProfileName("Someone");
            SaveData.SetProfileName(raw);
            Assert.AreEqual(SaveData.DefaultName, SaveData.GetProfileName());
        }

        [Test]
        public void PictureChoiceIsSavedAndNeverNegative()
        {
            SaveData.SetAvatar(7);
            Assert.AreEqual(7, SaveData.GetAvatar());
            SaveData.SetAvatar(-3);
            Assert.AreEqual(0, SaveData.GetAvatar());
        }

        // ---- First-try wins ----

        [Test]
        public void FirstTryWinCountsOnceForAFreshLevel()
        {
            Assert.IsTrue(SaveData.CountFirstTryWin(4, true));
            SaveData.Complete(4, 2, Levels);
            Assert.AreEqual(1, SaveData.GetFirstTryWins());

            // Replaying the same level, even without a loss, does not count again.
            Assert.IsFalse(SaveData.CountFirstTryWin(4, true));
            Assert.AreEqual(1, SaveData.GetFirstTryWins());
        }

        [Test]
        public void WinAfterALossDoesNotCount()
        {
            Assert.IsFalse(SaveData.CountFirstTryWin(2, false));
            Assert.AreEqual(0, SaveData.GetFirstTryWins());
        }

        [Test]
        public void EachNewLevelCountsOnce()
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(SaveData.CountFirstTryWin(i, true));
                SaveData.Complete(i, 3, Levels);
            }

            Assert.AreEqual(3, SaveData.GetFirstTryWins());
        }

        // ---- Longest streak ----

        [Test]
        public void BestStreakKeepsTheRecordAfterTheStreakIsLost()
        {
            for (var d = 0; d < 4; d++)
            {
                SaveData.RegisterWin(Day(d));
            }

            Assert.AreEqual(4, SaveData.GetBestStreak(Day(3)));

            // Two days are skipped: the running streak is gone but the record stays.
            Assert.AreEqual(0, SaveData.GetStreak(Day(6)));
            Assert.AreEqual(4, SaveData.GetBestStreak(Day(6)));

            SaveData.RegisterWin(Day(6));
            Assert.AreEqual(1, SaveData.GetStreak(Day(6)));
            Assert.AreEqual(4, SaveData.GetBestStreak(Day(6)));
        }

        [Test]
        public void BestStreakGrowsWithTheRunningStreak()
        {
            for (var d = 0; d < 6; d++)
            {
                SaveData.RegisterWin(Day(d));
            }

            Assert.AreEqual(6, SaveData.GetBestStreak(Day(5)));
        }

        // ---- The week on the streak page ----

        [Test]
        public void StreakWeekMarksTheDaysOfTheStreakFromMonday()
        {
            // 30 Nov 2026 is a Monday.
            SaveData.RegisterWin(20261130);
            SaveData.RegisterWin(20261201);
            SaveData.RegisterWin(20261202);

            var week = SaveData.StreakWeek(20261202, out var todayIndex);
            Assert.AreEqual(2, todayIndex);
            CollectionAssert.AreEqual(new[] { true, true, true, false, false, false, false }, week);
        }

        [Test]
        public void StreakWeekKeepsYesterdaysStreakBeforeTodaysWin()
        {
            SaveData.RegisterWin(20261130);
            SaveData.RegisterWin(20261201);

            var week = SaveData.StreakWeek(20261202, out var todayIndex);
            Assert.AreEqual(2, todayIndex);
            CollectionAssert.AreEqual(new[] { true, true, false, false, false, false, false }, week);
        }

        [Test]
        public void StreakWeekEndsOnSundayAndStartsFresh()
        {
            SaveData.RegisterWin(20261204);
            SaveData.RegisterWin(20261205);
            SaveData.RegisterWin(20261206);

            var week = SaveData.StreakWeek(20261206, out var todayIndex);
            Assert.AreEqual(6, todayIndex);
            CollectionAssert.AreEqual(new[] { false, false, false, false, true, true, true }, week);

            // Monday of the next week: the streak goes on, but the new week has no day marked yet.
            var next = SaveData.StreakWeek(20261207, out todayIndex);
            Assert.AreEqual(0, todayIndex);
            CollectionAssert.AreEqual(new bool[7], next);
        }

        [Test]
        public void StreakWeekIsEmptyWithoutAStreak()
        {
            CollectionAssert.AreEqual(new bool[7], SaveData.StreakWeek(20261202, out _));
        }

        // ---- Daily wins ----

        [Test]
        public void DailyWinsCountEachDayOnce()
        {
            Assert.AreEqual(0, SaveData.GetDailyWins());
            SaveData.CompleteDaily(Day(0), 3);
            SaveData.CompleteDaily(Day(0), 3);
            Assert.AreEqual(1, SaveData.GetDailyWins());
            SaveData.CompleteDaily(Day(1), 2);
            Assert.AreEqual(2, SaveData.GetDailyWins());
        }

        [Test]
        public void ResetAllClearsTheProfileAndStats()
        {
            SaveData.SetProfileName("Someone");
            SaveData.SetAvatar(5);
            SaveData.CountFirstTryWin(1, true);
            SaveData.RegisterWin(Day(0));
            SaveData.CompleteDaily(Day(0), 3);

            SaveData.ResetAll(Levels);

            Assert.AreEqual(SaveData.DefaultName, SaveData.GetProfileName());
            Assert.AreEqual(0, SaveData.GetAvatar());
            Assert.AreEqual(0, SaveData.GetFirstTryWins());
            Assert.AreEqual(0, SaveData.GetDailyWins());
            Assert.AreEqual(0, SaveData.GetBestStreak(Day(0)));
        }

        // ---- Music and sound switches ----

        private static GameObject MakeAudio(out AudioManager manager)
        {
            var go = new GameObject("TestAudio");
            manager = AudioManager.Create(go.transform, null, 1f, 0f);
            return go;
        }

        [Test]
        public void MusicAndSoundSwitchIndependently()
        {
            PlayerPrefs.DeleteKey("music_muted");
            PlayerPrefs.DeleteKey("sfx_muted");
            PlayerPrefs.DeleteKey("sound_muted");
            var go = MakeAudio(out _);
            try
            {
                Assert.IsFalse(AudioManager.MusicMuted);
                Assert.IsFalse(AudioManager.SoundMuted);

                AudioManager.SetMusicMuted(true);
                Assert.IsTrue(AudioManager.MusicMuted);
                Assert.IsFalse(AudioManager.SoundMuted);
                Assert.IsFalse(AudioManager.Muted);

                AudioManager.SetSoundMuted(true);
                Assert.IsTrue(AudioManager.Muted);

                AudioManager.SetMusicMuted(false);
                Assert.IsFalse(AudioManager.MusicMuted);
                Assert.IsTrue(AudioManager.SoundMuted);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                PlayerPrefs.DeleteKey("music_muted");
                PlayerPrefs.DeleteKey("sfx_muted");
            }
        }

        [Test]
        public void QuickSwitchTurnsBothOffAndOn()
        {
            PlayerPrefs.DeleteKey("music_muted");
            PlayerPrefs.DeleteKey("sfx_muted");
            PlayerPrefs.DeleteKey("sound_muted");
            var go = MakeAudio(out _);
            try
            {
                AudioManager.SetMuted(true);
                Assert.IsTrue(AudioManager.MusicMuted);
                Assert.IsTrue(AudioManager.SoundMuted);
                AudioManager.SetMuted(false);
                Assert.IsFalse(AudioManager.MusicMuted);
                Assert.IsFalse(AudioManager.SoundMuted);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                PlayerPrefs.DeleteKey("music_muted");
                PlayerPrefs.DeleteKey("sfx_muted");
            }
        }

        [Test]
        public void OldSingleSwitchCarriesOverToBoth()
        {
            PlayerPrefs.DeleteKey("music_muted");
            PlayerPrefs.DeleteKey("sfx_muted");
            PlayerPrefs.SetInt("sound_muted", 1);
            var go = MakeAudio(out _);
            try
            {
                Assert.IsTrue(AudioManager.MusicMuted);
                Assert.IsTrue(AudioManager.SoundMuted);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                PlayerPrefs.DeleteKey("sound_muted");
                PlayerPrefs.DeleteKey("music_muted");
                PlayerPrefs.DeleteKey("sfx_muted");
            }
        }
    }
}
