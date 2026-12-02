using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    [CreateAssetMenu(menuName = "Game/Tile Set", fileName = "TileSet")]
    public class TileSet : ScriptableObject
    {
        [SerializeField] private Sprite baseSprite;
        [SerializeField] private List<TileDefinition> tiles = new List<TileDefinition>();

        public Sprite BaseSprite => baseSprite;
        public int Count => tiles.Count;
        public TileDefinition this[int index] => tiles[index];
        public IReadOnlyList<TileDefinition> Tiles => tiles;

        public TileDefinition Get(int index)
        {
            return tiles[index];
        }
    }
}
