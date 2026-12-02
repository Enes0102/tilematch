namespace Game.Level
{
    public static class LevelPresets
    {
        // Seeds and fruit counts were chosen with the difficulty tuner (Tools > TileMatch > Tune Difficulty) so that a
        // casual bot's win rate follows the target curve: easy to medium for normal levels, clearly harder every fifth level.
        private static readonly LevelSettings[] Table =
        {
            Make(101, 21, 4, 2, LevelShape.Rectangle, 10, 12, 0.70f, 0.80f),
            Make(102, 30, 5, 3, LevelShape.Diamond, 12, 14, 0.70f, 0.80f),
            Make(103, 45, 6, 4, LevelShape.Ring, 14, 16, 0.70f, 0.80f),
            Make(111, 84, 8, 5, LevelShape.Rectangle, 14, 16, 0.72f, 0.85f),
            Make(2105, 105, 11, 6, LevelShape.Random, 16, 18, 0.76f, 0.90f),
            Make(106, 54, 6, 4, LevelShape.Diamond, 14, 16, 0.72f, 0.85f),
            Make(107, 60, 7, 4, LevelShape.LetterH, 14, 16, 0.72f, 0.85f),
            Make(115, 66, 7, 5, LevelShape.Ring, 14, 16, 0.72f, 0.85f),
            Make(109, 72, 8, 5, LevelShape.LetterT, 16, 18, 0.72f, 0.85f),
            Make(2138, 108, 11, 6, LevelShape.Rectangle, 16, 20, 0.76f, 0.90f),
            Make(146, 78, 9, 5, LevelShape.Diamond, 16, 18, 0.74f, 0.85f),
            Make(119, 84, 9, 6, LevelShape.Ring, 16, 18, 0.74f, 0.88f),
            Make(120, 87, 9, 6, LevelShape.LetterH, 16, 18, 0.74f, 0.88f),
            Make(114, 90, 10, 6, LevelShape.Random, 14, 18, 0.76f, 0.90f),
            Make(2122, 120, 12, 7, LevelShape.Random, 16, 20, 0.77f, 0.90f),
            Make(130, 96, 10, 6, LevelShape.Rectangle, 16, 18, 0.76f, 0.90f),
            Make(131, 99, 10, 7, LevelShape.Ring, 16, 20, 0.76f, 0.90f),
            Make(118, 102, 11, 7, LevelShape.Random, 16, 18, 0.77f, 0.90f),
            Make(119, 105, 11, 7, LevelShape.Rectangle, 16, 18, 0.77f, 0.90f),
            Make(155, 129, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(149, 111, 12, 7, LevelShape.LetterH, 16, 20, 0.77f, 0.90f),
            Make(129, 114, 12, 7, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1123, 117, 11, 8, LevelShape.Ring, 16, 20, 0.78f, 0.90f),
            Make(1138, 120, 11, 8, LevelShape.Rectangle, 16, 20, 0.78f, 0.90f),
            Make(132, 138, 12, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(147, 126, 12, 8, LevelShape.Rectangle, 16, 20, 0.78f, 0.90f),
            Make(148, 129, 12, 8, LevelShape.LetterH, 16, 20, 0.78f, 0.90f),
            Make(1128, 132, 11, 8, LevelShape.Ring, 16, 20, 0.78f, 0.90f),
            Make(136, 135, 12, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(144, 138, 12, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(330, 138, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(359, 141, 12, 8, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(332, 144, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(333, 147, 12, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(369, 150, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(335, 138, 12, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(350, 141, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(344, 144, 12, 8, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(366, 147, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(339, 150, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(340, 141, 12, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(348, 144, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(349, 147, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1350, 150, 12, 8, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(358, 153, 14, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(345, 141, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(360, 144, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(368, 147, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(362, 150, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(377, 153, 14, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(350, 144, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(379, 147, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(373, 150, 13, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1367, 153, 13, 8, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(368, 156, 15, 8, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1383, 144, 13, 9, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(356, 147, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(385, 150, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(1365, 153, 13, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(373, 156, 15, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(360, 147, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1361, 150, 13, 9, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(362, 153, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1370, 156, 13, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(364, 159, 16, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(5365, 147, 12, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(1394, 150, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(3367, 153, 13, 9, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(1403, 156, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(3376, 159, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(1412, 150, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1413, 153, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(414, 156, 15, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1373, 159, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(1381, 162, 15, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1389, 150, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(1404, 153, 15, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(5377, 156, 13, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(3378, 159, 14, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1386, 162, 16, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(3387, 153, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(5409, 156, 13, 10, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(3417, 159, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(10439, 162, 12, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(412, 165, 17, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(3399, 153, 14, 10, LevelShape.Rectangle, 16, 18, 0.78f, 0.90f),
            Make(3386, 156, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(5408, 159, 13, 10, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(5395, 162, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(9431, 165, 15, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(3404, 156, 15, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(16461, 159, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(3392, 162, 15, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(12435, 165, 13, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(1394, 168, 17, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(8423, 156, 14, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(5403, 159, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(7446, 162, 13, 9, LevelShape.Random, 16, 18, 0.78f, 0.90f),
            Make(5398, 165, 14, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f),
            Make(7399, 168, 15, 10, LevelShape.Random, 16, 20, 0.78f, 0.90f)
        };

        public static int Count => Table.Length;

        public const int HardEvery = 5;

        /// <summary>Every fifth level (5, 10, 15 ...) is a hard level.</summary>
        public static bool IsHard(int levelIndex)
        {
            return levelIndex >= 0 && (levelIndex + 1) % HardEvery == 0;
        }

        public static LevelSettings Get(int index)
        {
            if (index < 0 || index >= Table.Length)
            {
                throw new System.ArgumentOutOfRangeException(nameof(index));
            }

            return Table[index];
        }

        private static LevelSettings Make(int seed, int tiles, int types, int layers, LevelShape shape, int w, int h, float decay, float shift)
        {
            return new LevelSettings
            {
                seed = seed,
                tileCount = tiles,
                typeCount = types,
                layerCount = layers,
                shape = shape,
                widthUnits = w,
                heightUnits = h,
                layerDecay = decay,
                shiftChance = shift
            };
        }
    }
}
