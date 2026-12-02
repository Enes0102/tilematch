using UnityEngine;

namespace Game.Core
{
    public readonly struct ScreenLayout
    {
        public ScreenLayout(Rect safe, Rect hud, Rect board, Rect tray, Rect buttons, Rect bottom, float slotSize)
        {
            Safe = safe;
            Hud = hud;
            Board = board;
            Tray = tray;
            Buttons = buttons;
            Bottom = bottom;
            SlotSize = slotSize;
        }

        public Rect Safe { get; }
        public Rect Hud { get; }
        public Rect Board { get; }
        public Rect Tray { get; }
        public Rect Buttons { get; }
        public Rect Bottom { get; }
        public float SlotSize { get; }

        public static ScreenLayout Compute(Vector2 cameraPosition, float viewWidth, float viewHeight, Rect safeNormalized, GameConfig config, int slotCount)
        {
            var left = cameraPosition.x - viewWidth * 0.5f;
            var bottomY = cameraPosition.y - viewHeight * 0.5f;
            var safe = new Rect(
                left + safeNormalized.xMin * viewWidth,
                bottomY + safeNormalized.yMin * viewHeight,
                safeNormalized.width * viewWidth,
                safeNormalized.height * viewHeight);

            var h = safe.height;
            var usableWidth = safe.width * config.WidthUsage;
            var slotSize = Mathf.Min(usableWidth / slotCount, h * config.MaxSlotHeightRatio);
            var trayWidth = slotSize * slotCount;
            var trayHeight = slotSize * config.TrayHeightRatio;
            var centerX = safe.center.x;

            var bottomRect = new Rect(safe.xMin, safe.yMin, safe.width, h * config.BottomMarginRatio);
            var buttonsRect = new Rect(safe.xMin, bottomRect.yMax, safe.width, h * config.ButtonsHeightRatio);
            var trayRect = new Rect(centerX - trayWidth * 0.5f, buttonsRect.yMax, trayWidth, trayHeight);
            var hudRect = new Rect(safe.xMin, safe.yMax - h * config.HudHeightRatio, safe.width, h * config.HudHeightRatio);
            var boardBottom = trayRect.yMax + h * config.TrayBoardGapRatio;
            var boardRect = new Rect(centerX - usableWidth * 0.5f, boardBottom, usableWidth, Mathf.Max(0.1f, hudRect.yMin - boardBottom));

            return new ScreenLayout(safe, hudRect, boardRect, trayRect, buttonsRect, bottomRect, slotSize);
        }
    }
}
