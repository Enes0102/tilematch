using System;
using System.Collections.Generic;
using Game.Board;
using Game.Tray;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class TrayModelEdgeTests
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
        public void NullTileThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new TrayModel().Add(null));
        }

        [Test]
        public void DefaultCapacityIsSevenAndMatchSizeIsThree()
        {
            Assert.AreEqual(7, new TrayModel().Capacity);
            Assert.AreEqual(3, TrayModel.MatchSize);
        }

        [Test]
        public void CustomCapacityIsRespected()
        {
            var tray = new TrayModel(3);
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(2));
            Assert.IsTrue(tray.IsFull);
            Assert.Throws<InvalidOperationException>(() => tray.Add(T(0)));
        }

        [Test]
        public void SixOfSameTypeMakeTwoSeparateMatches()
        {
            var tray = new TrayModel();
            var matches = 0;
            for (var i = 0; i < 6; i++)
            {
                var result = tray.Add(T(0));
                if (result.HasMatch)
                {
                    matches++;
                    Assert.AreEqual(3, result.Matched.Count);
                }
            }

            Assert.AreEqual(2, matches);
            Assert.AreEqual(0, tray.Count);
        }

        [Test]
        public void InterleavedTypesStayGroupedAndMatchAtThree()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(0));
            tray.Add(T(1));
            Assert.AreEqual(new[] { 0, 0, 1, 1 }, Types(tray));
            var result = tray.Add(T(0));
            Assert.IsTrue(result.HasMatch);
            Assert.AreEqual(2, result.InsertIndex);
            Assert.AreEqual(new[] { 1, 1 }, Types(tray));
        }

        [Test]
        public void InsertIndexAfterMatchReflectsShiftedTray()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(2));
            tray.Add(T(0));
            tray.Add(T(0));
            Assert.AreEqual(new[] { 1, 2 }, Types(tray));

            var first = tray.Add(T(2));
            Assert.AreEqual(2, first.InsertIndex);
            var second = tray.Add(T(1));
            Assert.AreEqual(1, second.InsertIndex);
            Assert.AreEqual(new[] { 1, 1, 2, 2 }, Types(tray));
        }

        [Test]
        public void MatchedListHoldsTheGroupInTrayOrder()
        {
            var tray = new TrayModel();
            var a = T(5);
            var b = T(5);
            var c = T(5);
            tray.Add(a);
            tray.Add(T(1));
            tray.Add(b);
            var result = tray.Add(c);
            Assert.AreSame(a, result.Matched[0]);
            Assert.AreSame(b, result.Matched[1]);
            Assert.AreSame(c, result.Matched[2]);
            Assert.AreEqual(new[] { 1 }, Types(tray));
        }

        [Test]
        public void NoMatchResultHasNoMatchedList()
        {
            var result = new TrayModel().Add(T(0));
            Assert.IsFalse(result.HasMatch);
            Assert.IsNull(result.Matched);
            Assert.AreEqual(0, result.InsertIndex);
        }

        [Test]
        public void CountOfTypeCountsOnlyThatType()
        {
            var tray = new TrayModel();
            tray.Add(T(0));
            tray.Add(T(1));
            tray.Add(T(0));
            Assert.AreEqual(2, tray.CountOfType(0));
            Assert.AreEqual(1, tray.CountOfType(1));
            Assert.AreEqual(0, tray.CountOfType(9));
        }

        [Test]
        public void SeventhDistinctTileFillsTrayButSixthDoesNot()
        {
            var tray = new TrayModel();
            for (var i = 0; i < 6; i++)
            {
                tray.Add(T(i));
            }

            Assert.IsFalse(tray.IsFull);
            tray.Add(T(6));
            Assert.IsTrue(tray.IsFull);
        }

        [Test]
        public void RandomSequencesKeepTypesContiguousAndBelowMatchSize()
        {
            var rng = new System.Random(12345);
            var tray = new TrayModel();
            for (var step = 0; step < 2000; step++)
            {
                if (tray.IsFull)
                {
                    tray = new TrayModel();
                }

                tray.Add(T(rng.Next(0, 5)));

                var seen = new HashSet<int>();
                var previous = -1;
                for (var i = 0; i < tray.Count; i++)
                {
                    var type = tray.Items[i].TypeIndex;
                    if (type != previous)
                    {
                        Assert.IsTrue(seen.Add(type), "type " + type + " split at step " + step);
                        previous = type;
                    }
                }

                for (var type = 0; type < 5; type++)
                {
                    Assert.Less(tray.CountOfType(type), TrayModel.MatchSize);
                }
            }
        }
    }
}
