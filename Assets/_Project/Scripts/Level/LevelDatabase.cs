using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    [CreateAssetMenu(menuName = "Game/Level Database", fileName = "LevelDatabase")]
    public class LevelDatabase : ScriptableObject
    {
        [SerializeField] private List<LevelData> levels = new List<LevelData>();

        public int Count => levels.Count;
        public IReadOnlyList<LevelData> Levels => levels;
        public LevelData this[int index] => levels[index];

        public LevelData Get(int index)
        {
            return levels[index];
        }
    }
}
