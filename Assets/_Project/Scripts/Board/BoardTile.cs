using Game.Level;
using UnityEngine;

namespace Game.Board
{
    public sealed class BoardTile
    {
        public BoardTile(int id, Vector2Int position, int layer, int typeIndex, TileKind kind = TileKind.Normal)
        {
            Id = id;
            Position = position;
            Layer = layer;
            TypeIndex = typeIndex;
            Kind = kind;
        }

        public int Id { get; }
        public Vector2Int Position { get; }
        public int Layer { get; }
        public int TypeIndex { get; set; }
        public TileKind Kind { get; }

        /// <summary>Not pickable right now: something lies on top of it, or it is still frozen.</summary>
        public bool IsBlocked { get; internal set; }

        /// <summary>Something lies on top of it (ignores ice).</summary>
        public bool IsCovered { get; internal set; }

        /// <summary>An ice tile that has not thawed yet. Frozen tiles are also reported as blocked.</summary>
        public bool IsFrozen { get; internal set; }
        public bool IsRemoved { get; internal set; }
    }
}
