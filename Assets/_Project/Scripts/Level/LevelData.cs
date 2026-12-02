using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    [Serializable]
    public struct TilePlacement
    {
        public Vector2Int position;
        public int layer;
        public int typeIndex;

        public TilePlacement(Vector2Int position, int layer, int typeIndex)
        {
            this.position = position;
            this.layer = layer;
            this.typeIndex = typeIndex;
        }
    }

    [CreateAssetMenu(menuName = "Game/Level Data", fileName = "LevelData")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] private TileSet tileSet;
        [SerializeField] private List<TilePlacement> placements = new List<TilePlacement>();
        [SerializeField] private int targetScore;

        public TileSet TileSet => tileSet;
        public IReadOnlyList<TilePlacement> Placements => placements;
        public int TargetScore => targetScore;
    }
}
