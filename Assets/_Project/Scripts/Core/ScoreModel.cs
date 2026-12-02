using System;

namespace Game.Core
{
    public sealed class ScoreModel
    {
        private readonly ScoreSettings settings;

        public ScoreModel(ScoreSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public int Total { get; private set; }

        public int CalculateMatchPoints(int combo)
        {
            var bonus = Math.Min(Math.Max(0, combo - 1) * settings.ComboBonusPerStep, settings.MaxComboBonus);
            return settings.BasePoints + Math.Max(0, bonus);
        }

        public int AddMatch(int combo)
        {
            var points = CalculateMatchPoints(combo);
            Total += points;
            return points;
        }

        public int AddLevelBonus()
        {
            var points = settings.LevelCompleteBonus;
            Total += points;
            return points;
        }
    }
}
