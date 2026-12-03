using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Special tile behaviours. Normal tiles are the default, so older level files keep loading.</summary>
    public enum TileKind
    {
        Normal = 0,
        /// <summary>Shows a question mark until the tiles on top of it are gone. Looks only; it never changes what can be picked.</summary>
        Hidden = 1,
        /// <summary>Frozen until a tile next to it (same layer) has been taken.</summary>
        Ice = 2
    }

    [Serializable]
    public struct TilePlacement
    {
        public Vector2Int position;
        public int layer;
        public int typeIndex;
        public TileKind kind;

        public TilePlacement(Vector2Int position, int layer, int typeIndex, TileKind kind = TileKind.Normal)
        {
            this.position = position;
            this.layer = layer;
            this.typeIndex = typeIndex;
            this.kind = kind;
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
