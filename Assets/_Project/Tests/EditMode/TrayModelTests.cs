using Game.Board;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class TrayModelTests
    {
        private static int nextId;

        private static BoardTile T(int type)
        {
            return new BoardTile(nextId++, Vector2Int.zero, 0, type);
        }

        private static int[] Types(TrayModel tray)
        {
            var result = new int[tray.Count];
            for (var i = 0; i < tray.Count; i++)
            {
                result[i] = tray.Items[i].TypeIndex;
            }

            return result;
        }

        [Test]
        public void NewTypeIsAppendedAtEnd()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            var result = tray.Add(T(1));
            Assert.AreEqual(1, result.InsertIndex);
            Assert.AreEqual(new[] { 0, 1 }, Types(tray));
        }

        [Test]
        public void SameTypeInsertsRightAfterLastOfThatType()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(2));
            var result = tray.Add(T(0));
            Assert.AreEqual(1, result.InsertIndex);
            Assert.AreEqual(new[] { 0, 0, 1, 2 }, Types(tray));
        }

        [Test]
        public void InsertsAfterLastOfTypeNotFirst()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(0));
            tray.Add(T(2));
            Assert.AreEqual(new[] { 0, 0, 1, 2 }, Types(tray));
            var result = tray.Add(T(1));
            Assert.AreEqual(3, result.InsertIndex);
            Assert.AreEqual(new[] { 0, 0, 1, 1, 2 }, Types(tray));
        }

        [Test]
        public void ThreeOfAKindAreRemovedAndRestShiftsLeft()
        {
            var tray = new TrayModel();
            tray.Add(T(1));
            tray.Add(T(0));
            tray.Add(T(2));
            tray.Add(T(0));
            var result = tray.Add(T(0));
            Assert.IsTrue(result.HasMatch);
            Assert.AreEqual(3, result.Matched.Count);
            Assert.AreEqual(new[] { 1, 2 }, Types(tray));
        }

        [Test]
        public void TwoOfAKindDoNotMatch()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            var result = tray.Add(T(0));
            Assert.IsFalse(result.HasMatch);
            Assert.AreEqual(2, tray.Count);
        }

        [Test]
        public void MatchedTilesAreTheOnesInTray()
        {
            var tray = new TrayModel();
            var a = T(3);
            var b = T(3);
            var c = T(3);
            tray.Add(a);
            tray.Add(b);
            var result = tray.Add(c);
            CollectionAssert.AreEquivalent(new[] { a, b, c }, result.Matched);
            Assert.AreEqual(0, tray.Count);
        }

        [Test]
        public void IsFullAtCapacity()
        {
            var tray = new TrayModel();
            for (var i = 0; i < 7; i++)
            {
                Assert.IsFalse(tray.IsFull);
                tray.Add(T(i));
            }

            Assert.IsTrue(tray.IsFull);
        }

        [Test]
        public void AddToFullTrayThrows()
        {
            var tray = new TrayModel();
            for (var i = 0; i < 7; i++)
            {
                tray.Add(T(i));
            }

            Assert.Throws<System.InvalidOperationException>(() => tray.Add(T(0)));
        }

        [Test]
        public void SeventhTileCompletingTripleLeavesTrayNotFull()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(0));
            for (var i = 1; i <= 4; i++)
            {
                tray.Add(T(i));
            }

            Assert.AreEqual(6, tray.Count);
            var result = tray.Add(T(0));
            Assert.IsTrue(result.HasMatch);
            Assert.AreEqual(4, tray.Count);
            Assert.IsFalse(tray.IsFull);
        }
    }
}
