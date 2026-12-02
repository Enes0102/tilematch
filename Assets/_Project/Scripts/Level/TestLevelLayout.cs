using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    public static class TestLevelLayout
    {
        public const int TypeCount = 4;
        public const int TargetScore = 300;

        private static readonly int[] Xs = { 0, 2, 4, 6, 0, 2, 4, 6, 0, 2, 4, 6, 1, 3, 5, 1, 3, 7, 2, 4, 3 };
        private static readonly int[] Ys = { 0, 0, 0, 0, 2, 2, 2, 2, 4, 4, 4, 4, 1, 1, 1, 3, 3, 1, 2, 2, 4 };
        private static readonly int[] Layers = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2, 2 };
        private static readonly int[] Types = { 3, 0, 2, 3, 2, 1, 1, 1, 0, 0, 0, 2, 1, 0, 2, 2, 0, 2, 1, 1, 3 };

        public static List<TilePlacement> CreatePlacements()
        {
            var list = new List<TilePlacement>(Xs.Length);
            for (var i = 0; i < Xs.Length; i++)
            {
                list.Add(new TilePlacement(new Vector2Int(Xs[i], Ys[i]), Layers[i], Types[i]));
            }

            return list;
        }
    }
}
