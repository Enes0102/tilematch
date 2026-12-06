using Game.Audio;
using TMPro;
using UnityEngine;

namespace Game.Core
{
    [CreateAssetMenu(menuName = "Game/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Animation")]
        [SerializeField] private float flyDuration = 0.22f;
        [SerializeField] private float matchHoldDuration = 0.08f;
        [SerializeField] private float matchPopDuration = 0.18f;
        [SerializeField] private float shiftDuration = 0.15f;
        [SerializeField] private float blockedFadeDuration = 0.14f;

        [Header("Feel")]
        [SerializeField] private float squashDuration = 0.07f;
        [SerializeField] private float landBounceDuration = 0.18f;
        [SerializeField] private float gatherDuration = 0.16f;
        [SerializeField] private float introLayerDelay = 0.13f;
        [SerializeField] private float introDropDuration = 0.5f;
        [SerializeField] private float introDropHeight = 3.2f;
        [SerializeField] private float openFlashDuration = 0.35f;

        [Header("Ui and Audio")]
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private Material uiTextMaterial;
        [SerializeField] private TMP_FontAsset titleFont;
        [SerializeField] private Material titleMaterial;
        [SerializeField] private SoundBank soundBank;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.9f;
        [SerializeField, Range(0f, 0.2f)] private float pitchVariation = 0.04f;
        [SerializeField] private ScoreSettings scoreSettings = new ScoreSettings();

        [Header("Tile Look")]
        [SerializeField] private Color blockedTint = new Color(0.36f, 0.46f, 0.38f, 1f);
        [SerializeField, Range(0.3f, 1f)] private float faceFill = 0.72f;
        [SerializeField, Range(-0.2f, 0.2f)] private float faceOffsetY = 0.04f;
        [SerializeField] private Color shadowColor = new Color(0.05f, 0.18f, 0.05f, 0.32f);
        [SerializeField] private Vector2 shadowOffset = new Vector2(0.02f, -0.07f);
        [SerializeField, Range(0.8f, 1.4f)] private float shadowScale = 1.06f;

        [Header("Tray Look")]
        [SerializeField, Range(0.5f, 1f)] private float trayTileRatio = 0.94f;
        [SerializeField, Range(0.9f, 1.5f)] private float trayHeightRatio = 1.12f;
        [SerializeField] private Color trayColor = new Color(0.27f, 0.34f, 0.13f, 1f);
        [SerializeField] private Color trayRimColor = new Color(0.16f, 0.21f, 0.07f, 1f);
        [SerializeField] private Color trayInnerColor = new Color(0.21f, 0.27f, 0.09f, 1f);

        [Header("Background")]
        [SerializeField] private Color backgroundTop = new Color(0.78f, 0.90f, 0.46f, 1f);
        [SerializeField] private Color backgroundMiddle = new Color(0.66f, 0.84f, 0.50f, 1f);
        [SerializeField] private Color backgroundBottom = new Color(0.62f, 0.80f, 0.64f, 1f);
        [SerializeField] private Color backgroundGlow = new Color(0.62f, 0.55f, 0.90f, 1f);
        [SerializeField, Range(0f, 1f)] private float backgroundGlowStrength = 0.38f;

        [Header("Layout")]
        [SerializeField] private float maxHalfCellLimit = 3f;
        [SerializeField, Range(0.5f, 1f)] private float boardWidthRatio = 0.9f;
        [SerializeField, Range(0f, 0.4f)] private float hudHeightRatio = 0.18f;
        [SerializeField, Range(0f, 0.3f)] private float buttonsHeightRatio = 0.10f;
        [SerializeField, Range(0f, 0.2f)] private float bottomMarginRatio = 0.05f;
        [SerializeField, Range(0f, 0.1f)] private float trayBoardGapRatio = 0.02f;
        [SerializeField, Range(0.03f, 0.2f)] private float maxSlotHeightRatio = 0.09f;

        public float SquashDuration => squashDuration;
        public float LandBounceDuration => landBounceDuration;
        public float GatherDuration => gatherDuration;
        public float IntroLayerDelay => introLayerDelay;
        public float IntroDropDuration => introDropDuration;
        public float IntroDropHeight => introDropHeight;
        public float OpenFlashDuration => openFlashDuration;
        public TMP_FontAsset UiFont => uiFont;
        public Material UiTextMaterial => uiTextMaterial;
        public TMP_FontAsset TitleFont => titleFont;
        public Material TitleMaterial => titleMaterial;
        public SoundBank SoundBank => soundBank;
        public float MasterVolume => masterVolume;
        public float PitchVariation => pitchVariation;
        public ScoreSettings ScoreSettings => scoreSettings;
        public float FlyDuration => flyDuration;
        public float MatchHoldDuration => matchHoldDuration;
        public float MatchPopDuration => matchPopDuration;
        public float ShiftDuration => shiftDuration;
        public float BlockedFadeDuration => blockedFadeDuration;
        public Color BlockedTint => blockedTint;
        public float FaceFill => faceFill;
        public float FaceOffsetY => faceOffsetY;
        public Color ShadowColor => shadowColor;
        public Vector2 ShadowOffset => shadowOffset;
        public float ShadowScale => shadowScale;
        public float TrayTileRatio => trayTileRatio;
        public float TrayHeightRatio => trayHeightRatio;
        public Color TrayColor => trayColor;
        public Color TrayRimColor => trayRimColor;
        public Color TrayInnerColor => trayInnerColor;
        public Color BackgroundTop => backgroundTop;
        public Color BackgroundMiddle => backgroundMiddle;
        public Color BackgroundBottom => backgroundBottom;
        public Color BackgroundGlow => backgroundGlow;
        public float BackgroundGlowStrength => backgroundGlowStrength;
        public float MaxHalfCell => maxHalfCellLimit;
        public float WidthUsage => boardWidthRatio;
        public float HudHeightRatio => hudHeightRatio;
        public float ButtonsHeightRatio => buttonsHeightRatio;
        public float BottomMarginRatio => bottomMarginRatio;
        public float TrayBoardGapRatio => trayBoardGapRatio;
        public float MaxSlotHeightRatio => maxSlotHeightRatio;
    }
}
