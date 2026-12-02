using UnityEngine;

namespace Game.Level
{
    [CreateAssetMenu(menuName = "Game/Tile Definition", fileName = "TileDefinition")]
    public class TileDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private Sprite sprite;

        public string Id => id;
        public Sprite Sprite => sprite;
    }
}
