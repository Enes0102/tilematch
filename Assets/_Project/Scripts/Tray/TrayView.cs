using System;
using System.Collections;
using System.Collections.Generic;
using Game.Board;
using Game.Core;
using Game.Fx;
using Game.UI;
using UnityEngine;

namespace Game.Tray
{
    public sealed class TrayView : MonoBehaviour
    {
        private const int SortingBase = 9000;
        private const int BarSortingOrder = 8000;
        private static Color WarningColor => new Color(0.86f, 0.24f, 0.2f, 1f);

        private readonly List<TileView> shown = new List<TileView>();
        private readonly List<SpriteRenderer> tintTargets = new List<SpriteRenderer>();
        private readonly List<Color> tintBase = new List<Color>();
        private GameConfig config;
        // Measured on the artist's tray_frame picture, as fractions of the frame's width.
        private const int ArtSlotCount = 7;
        private const float ArtFirstSlot = 0.0833f;
        private const float ArtSlotSpacing = 0.1385f;
        private const float ArtSlotInner = 0.121f;

        private Sprite frameArt;
        private float[] slotX;
        private Sprite barSprite;
        private Sprite litSprite;
        private Sprite insetSprite;
        private Sprite wellSprite;
        private Sprite shadowSprite;
        private int capacity;
        private Vector2 center;
        private float slotSize;
        private float tileScale;
        private int pendingMatches;
        private Coroutine warning;

        public bool IsResolving => pendingMatches > 0;
        public int ShownCount => shown.Count;
        public float BarHeight { get; private set; }

        public bool IsSettled
        {
            get
            {
                if (pendingMatches > 0)
                {
                    return false;
                }

                for (var i = 0; i < shown.Count; i++)
                {
                    if (shown[i].IsFlying)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Build(int slotCount, GameConfig gameConfig, Vector2 trayCenter, float width, float boardTileWorldSize)
        {
            config = gameConfig;
            capacity = slotCount;
            center = trayCenter;
            slotSize = width / slotCount;
            tileScale = slotSize * config.TrayTileRatio / boardTileWorldSize;
            BarHeight = slotSize * config.TrayHeightRatio;

            // With the artist's tray frame, its seven square slots decide where the tiles sit.
            frameArt = slotCount == ArtSlotCount ? UiArt.Get("tray_frame") : null;
            slotX = null;
            if (frameArt != null)
            {
                BarHeight = width * frameArt.rect.height / frameArt.rect.width;
                slotX = new float[slotCount];
                for (var i = 0; i < slotCount; i++)
                {
                    slotX[i] = trayCenter.x + (ArtFirstSlot + i * ArtSlotSpacing - 0.5f) * width;
                }

                slotSize = ArtSlotSpacing * width;
                tileScale = ArtSlotInner * width * 0.94f / boardTileWorldSize;
            }

            ReleaseSprites();
            barSprite = SpriteFactory.CreateSlicedRoundedRect(BarHeight * 0.48f);
            litSprite = SpriteFactory.CreateSlicedRoundedRect(BarHeight * 0.48f, 1);
            insetSprite = SpriteFactory.CreateSlicedRoundedRect(BarHeight * 0.48f, 2);
            wellSprite = SpriteFactory.CreateSlicedRoundedRect(slotSize * 0.34f);
            shadowSprite = SpriteFactory.CreateSoftBlob();

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.position = new Vector3(center.x, center.y - BarHeight * 0.16f, 0f);
            var shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadowSprite;
            shadowRenderer.color = new Color(0.02f, 0.1f, 0.02f, 0.3f);
            shadowRenderer.sortingOrder = BarSortingOrder - 1;
            var blobSize = shadowSprite.bounds.size.x;
            var shadowWidth = (width + BarHeight * 0.5f) / SpriteFactory.BlobCoreRatio;
            var shadowHeight = (BarHeight * 1.25f) / SpriteFactory.BlobCoreRatio;
            shadowGo.transform.localScale = new Vector3(shadowWidth / blobSize, shadowHeight / blobSize, 1f);

            if (frameArt != null)
            {
                var frameGo = new GameObject("Frame");
                frameGo.transform.SetParent(transform, false);
                frameGo.transform.position = new Vector3(center.x, center.y, 0f);
                var frameRenderer = frameGo.AddComponent<SpriteRenderer>();
                frameRenderer.sprite = frameArt;
                frameRenderer.sortingOrder = BarSortingOrder + 1;
                var frameScale = width / frameArt.bounds.size.x;
                frameGo.transform.localScale = new Vector3(frameScale, frameScale, 1f);
                tintTargets.Add(frameRenderer);
                tintBase.Add(Color.white);
                return;
            }

            var rimPad = BarHeight * 0.09f;
            CreateBar("Rim", barSprite, new Vector2(center.x, center.y - BarHeight * 0.05f), new Vector2(width + rimPad, BarHeight + rimPad), config.TrayRimColor, BarSortingOrder, true);
            // Raised frame lit from above, with a pressed-in channel for the tiles.
            CreateBar("Bar", litSprite, center, new Vector2(width, BarHeight), config.TrayColor, BarSortingOrder + 1, true);
            CreateBar("Inner", insetSprite, new Vector2(center.x, center.y - BarHeight * 0.02f), new Vector2(width - slotSize * 0.14f, BarHeight - slotSize * 0.24f), config.TrayInnerColor, BarSortingOrder + 2, false);
            // Light catching the top of the frame.
            CreateBar("Highlight", barSprite, new Vector2(center.x, center.y + BarHeight * 0.40f), new Vector2(width - slotSize * 0.9f, BarHeight * 0.08f), new Color(1f, 0.95f, 0.8f, 0.35f), BarSortingOrder + 3, false);
            for (var i = 0; i < slotCount; i++)
            {
                var offset = (i - (slotCount - 1) * 0.5f) * slotSize;
                var wellCenter = new Vector2(center.x + offset, center.y - BarHeight * 0.02f);
                // Bright lip under each well plus the dark well itself reads as a pressed-in slot.
                CreateBar("WellLip" + i, wellSprite, wellCenter + new Vector2(0f, -slotSize * 0.04f), new Vector2(slotSize * 0.88f, slotSize * 0.88f), new Color(1f, 0.88f, 0.6f, 0.22f), BarSortingOrder + 4, false);
                CreateBar("Well" + i, wellSprite, wellCenter, new Vector2(slotSize * 0.84f, slotSize * 0.84f), new Color(0.16f, 0.06f, 0.01f, 0.5f), BarSortingOrder + 5, false);
            }
        }

        private void CreateBar(string objectName, Sprite sprite, Vector2 position, Vector2 size, Color color, int order, bool tintable)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = order;
            if (tintable)
            {
                tintTargets.Add(sr);
                tintBase.Add(color);
            }
        }

        private void OnDestroy()
        {
            ReleaseSprites();
        }

        private void ReleaseSprites()
        {
            SpriteFactory.Release(barSprite);
            SpriteFactory.Release(litSprite);
            SpriteFactory.Release(insetSprite);
            SpriteFactory.Release(wellSprite);
            SpriteFactory.Release(shadowSprite);
            barSprite = null;
            litSprite = null;
            insetSprite = null;
            wellSprite = null;
            shadowSprite = null;
        }

        public void SetWarning(bool on)
        {
            if (on && warning == null)
            {
                warning = StartCoroutine(WarningRoutine());
            }
            else if (!on && warning != null)
            {
                StopCoroutine(warning);
                warning = null;
                RestoreTint();
            }
        }

        private IEnumerator WarningRoutine()
        {
            var t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                var k = 0.5f - 0.5f * Mathf.Cos(t * 7f);
                for (var i = 0; i < tintTargets.Count; i++)
                {
                    tintTargets[i].color = Color.Lerp(tintBase[i], WarningColor, k);
                }

                yield return null;
            }
        }

        private void RestoreTint()
        {
            for (var i = 0; i < tintTargets.Count; i++)
            {
                tintTargets[i].color = tintBase[i];
            }
        }

        public void Receive(TileView view, int insertIndex, Action onLanded)
        {
            view.transform.SetParent(transform, true);
            insertIndex = Mathf.Clamp(insertIndex, 0, shown.Count);
            shown.Insert(insertIndex, view);
            Layout(view, onLanded);
        }

        public TileView Detach(BoardTile tile)
        {
            for (var i = 0; i < shown.Count; i++)
            {
                if (shown[i].Tile == tile)
                {
                    var view = shown[i];
                    shown.RemoveAt(i);
                    Layout(null, null);
                    return view;
                }
            }

            return null;
        }

        public void WobbleAll()
        {
            for (var i = 0; i < shown.Count; i++)
            {
                shown[i].Wobble();
            }
        }

        public void ResolveMatch(IReadOnlyList<BoardTile> matched, Action<Vector3> onBurst)
        {
            var ghosts = new List<TileView>(matched.Count);
            for (var i = shown.Count - 1; i >= 0; i--)
            {
                if (Contains(matched, shown[i].Tile))
                {
                    ghosts.Insert(0, shown[i]);
                    shown.RemoveAt(i);
                }
            }

            StartCoroutine(MatchRoutine(ghosts, onBurst));
        }

        private IEnumerator MatchRoutine(List<TileView> ghosts, Action<Vector3> onBurst)
        {
            pendingMatches++;
            var waiting = true;
            while (waiting)
            {
                waiting = false;
                for (var i = 0; i < ghosts.Count; i++)
                {
                    if (ghosts[i] != null && ghosts[i].IsFlying)
                    {
                        waiting = true;
                    }
                }

                if (waiting)
                {
                    yield return null;
                }
            }

            yield return new WaitForSeconds(0.1f);

            var sum = Vector3.zero;
            for (var i = 0; i < ghosts.Count; i++)
            {
                sum += ghosts[i].transform.position;
            }

            var point = sum / Mathf.Max(1, ghosts.Count);
            for (var i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].MoveTo(point, tileScale * 1.1f, config.GatherDuration, EaseType.InOutCubic, 0f, null);
            }

            yield return new WaitForSeconds(config.GatherDuration);

            for (var i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].PopOut(config.MatchPopDuration + 0.1f, i == 0 ? () => onBurst?.Invoke(point) : (Action)null, null);
            }

            yield return new WaitForSeconds(config.MatchPopDuration * 0.5f);
            Layout(null, null);
            yield return new WaitForSeconds(config.MatchPopDuration * 0.6f + config.ShiftDuration);
            pendingMatches--;
        }

        private void Layout(TileView arriving, Action onLanded)
        {
            for (var i = 0; i < shown.Count; i++)
            {
                var view = shown[i];
                view.SetSortingOrder(SortingBase + i * BoardView.PartsPerSlot);
                if (view == arriving)
                {
                    view.FlyTo(SlotPosition(i), tileScale, onLanded);
                }
                else
                {
                    view.ShiftTo(SlotPosition(i), tileScale);
                }
            }
        }

        private Vector3 SlotPosition(int index)
        {
            if (slotX != null)
            {
                return new Vector3(slotX[index], center.y + BarHeight * 0.05f, 0f);
            }

            var offset = (index - (capacity - 1) * 0.5f) * slotSize;
            return new Vector3(center.x + offset, center.y - BarHeight * 0.02f, 0f);
        }

        private static bool Contains(IReadOnlyList<BoardTile> list, BoardTile tile)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == tile)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
