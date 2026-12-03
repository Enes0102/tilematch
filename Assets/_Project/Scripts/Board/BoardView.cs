using System.Collections.Generic;
using System.Collections;
using Game.Audio;
using Game.Core;
using Game.Fx;
using Game.Level;
using UnityEngine;

namespace Game.Board
{
    public sealed class BoardView : MonoBehaviour
    {
        public const int LayerStride = 1000;
        public const int PartsPerSlot = 4;
        private const int MaxRowOffset = 99;

        private readonly Dictionary<BoardTile, TileView> views = new Dictionary<BoardTile, TileView>();
        private BoardModel model;
        private Sprite shadowSprite;
        private Vector2 areaCenter;
        private Vector2 unitCenter;
        private readonly Dictionary<int, Color> typeColors = new Dictionary<int, Color>();
        private TileSet tileSetRef;
        private float halfCell;
        private int sortMinX;
        private int sortMaxY;

        private const int TravelSortingOrder = 9500;

        public float TileWorldSize => halfCell * BoardModel.TileUnits;
        public Sprite ShadowSprite => shadowSprite;
        public float IntroDuration { get; private set; }

        public Color ColorOf(int typeIndex)
        {
            if (typeColors.TryGetValue(typeIndex, out var color))
            {
                return color;
            }

            color = SpriteColor.Average(tileSetRef.Get(typeIndex).Sprite);
            typeColors[typeIndex] = color;
            return color;
        }

        public static int ComputeSortingOrder(int layer, int rowOffset, int xParity)
        {
            var row = Mathf.Clamp(rowOffset, 0, MaxRowOffset);
            return layer * LayerStride + (row * 2 + (xParity & 1)) * PartsPerSlot;
        }

        public void Build(BoardModel boardModel, TileSet tileSet, GameConfig config, Vector2 center, Vector2 areaSize)
        {
            model = boardModel;
            tileSetRef = tileSet;
            areaCenter = center;

            if (shadowSprite == null)
            {
                shadowSprite = SpriteFactory.CreateSoftBlob();
            }

            var tiles = model.Tiles;
            var minX = int.MaxValue;
            var maxX = int.MinValue;
            var minY = int.MaxValue;
            var maxY = int.MinValue;
            for (var i = 0; i < tiles.Count; i++)
            {
                var p = tiles[i].Position;
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }

            if (tiles.Count == 0)
            {
                minX = maxX = minY = maxY = 0;
            }

            var unitsW = (maxX - minX) + BoardModel.TileUnits;
            var unitsH = (maxY - minY) + BoardModel.TileUnits;
            sortMinX = minX;
            sortMaxY = maxY;
            unitCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            halfCell = Mathf.Min(config.MaxHalfCell, areaSize.x / unitsW, areaSize.y / unitsH);

            var layerRank = new Dictionary<int, int>();
            var maxLayer = 0;
            var lastDelay = 0f;
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                var definition = tileSet.Get(tile.TypeIndex);
                var view = TileView.Create(transform, tile, tileSet.BaseSprite, definition.Sprite, shadowSprite, TileWorldSize, config);
                view.transform.position = UnitToWorld(tile.Position);
                view.SetSortingOrder(ComputeSortingOrder(tile.Layer, maxY - tile.Position.y, tile.Position.x - minX));
                views.Add(tile, view);

                layerRank.TryGetValue(tile.Layer, out var rank);
                layerRank[tile.Layer] = rank + 1;
                maxLayer = Mathf.Max(maxLayer, tile.Layer);
                var delay = 0.1f + tile.Layer * config.IntroLayerDelay + Mathf.Min(rank, 40) * 0.008f + (maxY - tile.Position.y) * 0.004f;
                lastDelay = Mathf.Max(lastDelay, delay);
                view.PlayIntro(delay, config.IntroDropHeight, config.IntroDropDuration, null);
            }

            IntroDuration = lastDelay + config.IntroDropDuration;
            StartCoroutine(IntroSounds(maxLayer, config.IntroLayerDelay, config.IntroDropDuration));
        }

        private static IEnumerator IntroSounds(int maxLayer, float layerDelay, float drop)
        {
            var elapsed = 0f;
            for (var layer = 0; layer <= maxLayer; layer++)
            {
                var at = 0.1f + layer * layerDelay + drop * 0.55f;
                while (elapsed < at)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                AudioManager.Play(SoundId.Land, 0.35f, 0.9f + layer * 0.05f);
            }
        }

        private void OnDestroy()
        {
            SpriteFactory.Release(shadowSprite);
            shadowSprite = null;
        }

        public Vector3 UnitToWorld(Vector2Int unit)
        {
            return new Vector3(
                areaCenter.x + (unit.x - unitCenter.x) * halfCell,
                areaCenter.y + (unit.y - unitCenter.y) * halfCell,
                0f);
        }

        public Vector2 WorldToUnit(Vector2 world)
        {
            return new Vector2(
                (world.x - areaCenter.x) / halfCell + unitCenter.x,
                (world.y - areaCenter.y) / halfCell + unitCenter.y);
        }

        public BoardTile PickAt(Vector2 world)
        {
            var point = WorldToUnit(world);
            var half = BoardModel.TileUnits * 0.5f;
            BoardTile best = null;
            var bestOrder = int.MinValue;
            foreach (var pair in views)
            {
                var tile = pair.Key;
                if (tile.IsRemoved)
                {
                    continue;
                }

                if (Mathf.Abs(point.x - tile.Position.x) > half || Mathf.Abs(point.y - tile.Position.y) > half)
                {
                    continue;
                }

                var order = pair.Value.SortingOrder;
                if (best == null || order > bestOrder)
                {
                    best = tile;
                    bestOrder = order;
                }
            }

            if (best == null || best.IsBlocked)
            {
                return null;
            }

            return best;
        }

        public TileView Detach(BoardTile tile)
        {
            if (!views.TryGetValue(tile, out var view))
            {
                return null;
            }

            views.Remove(tile);
            return view;
        }

        public void Reattach(TileView view)
        {
            var tile = view.Tile;
            view.transform.SetParent(transform, true);
            view.transform.rotation = Quaternion.identity;
            views[tile] = view;
            var final = ComputeSortingOrder(tile.Layer, sortMaxY - tile.Position.y, tile.Position.x - sortMinX);
            view.SetSortingOrder(TravelSortingOrder);
            view.MoveTo(UnitToWorld(tile.Position), 1f, 0.32f, EaseType.OutCubic, 0f, () => view.SetSortingOrder(final));
        }

        public void RefreshFaces()
        {
            foreach (var pair in views)
            {
                pair.Value.SetFace(tileSetRef.Get(pair.Key.TypeIndex).Sprite);
                pair.Value.Highlight();
            }
        }

        public void Refresh()
        {
            foreach (var pair in views)
            {
                pair.Value.SetBlocked(pair.Key.IsCovered);
                pair.Value.SetFrozen(pair.Key.IsFrozen);
            }
        }
    }
}
