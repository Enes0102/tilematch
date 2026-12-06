using System;
using UnityEngine;

namespace Game.Core
{
    [Serializable]
    public sealed class ScoreSettings
    {
        [SerializeField] private int basePoints = 30;
        [SerializeField] private int comboBonusPerStep = 10;
        [SerializeField] private int maxComboBonus = 200;
        [SerializeField] private float comboWindow = 5.2f;
        [SerializeField] private int levelCompleteBonus = 50;

        public int BasePoints => basePoints;
        public int ComboBonusPerStep => comboBonusPerStep;
        public int MaxComboBonus => maxComboBonus;
        public float ComboWindow => comboWindow;
        public int LevelCompleteBonus => levelCompleteBonus;

        public static ScoreSettings Default => new ScoreSettings();
    }
}
