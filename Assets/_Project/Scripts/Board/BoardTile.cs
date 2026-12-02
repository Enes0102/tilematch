using UnityEngine;

namespace Game.Board
{
    public sealed class BoardTile
    {
        public BoardTile(int id, Vector2Int position, int layer, int typeIndex)
        {
            Id = id;
            Position = position;
            Layer = layer;
            TypeIndex = typeIndex;
        }

        public int Id { get; }
        public Vector2Int Position { get; }
        public int Layer { get; }
        public int TypeIndex { get; set; }
        public bool IsBlocked { get; internal set; }
        public bool IsRemoved { get; internal set; }
    }
}
