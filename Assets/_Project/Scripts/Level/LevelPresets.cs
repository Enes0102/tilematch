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
            Make(144, 138, 12, 9, LevelShape.Random, 16, 20, 0.78f, 0.90f)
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
