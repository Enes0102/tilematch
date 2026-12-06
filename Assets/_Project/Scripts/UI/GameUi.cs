using Game.Core;
using Game.Fx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastSafe;
        private Vector2Int lastScreen;

        private void Awake()
        {
            rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafe || lastScreen.x != Screen.width || lastScreen.y != Screen.height)
            {
                Apply();
            }
        }

        private void Apply()
        {
            lastSafe = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            rect.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
            rect.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    public sealed class GameUi : MonoBehaviour
    {
        private RectTransform canvasRect;
        private Camera worldCamera;

        public GameHud Hud { get; private set; }
        public PauseView Pause { get; private set; }
        public WinView Win { get; private set; }
        public LoseView Lose { get; private set; }
        public LevelBanner Banner { get; private set; }
        public FloatingTextPool FloatText { get; private set; }
        public EdgeGlow Glow { get; private set; }

        public MainMenuView Menu { get; private set; }
        public LevelSelectView Levels { get; private set; }
        public SplashView Splash { get; private set; }
        public ShopView Shop { get; private set; }
        public ProfileView Profile { get; private set; }
        public SettingsView Settings { get; private set; }
        public ProfileEditView ProfileEdit { get; private set; }
        public StreakView Streak { get; private set; }

        /// <summary>Gives every screen its decorative fruit tiles; safe to call repeatedly.</summary>
        public void SetDecor(Sprite baseSprite, System.Collections.Generic.IReadOnlyList<Sprite> faces)
        {
            AvatarKit.SetFaces(faces);
            Menu.SetDecor(baseSprite, faces);
            Levels.SetDecor(baseSprite, faces);
            Win.SetDecor(baseSprite, faces, Color.white, true);
            Lose.SetDecor(baseSprite, faces, new Color(0.62f, 0.68f, 0.8f, 1f), false);
        }

        public bool ModalOpen => Pause.IsOpen || Win.IsOpen || Lose.IsOpen || Menu.IsOpen || Levels.IsOpen || Shop.IsOpen || Profile.IsOpen || Settings.IsOpen || ProfileEdit.IsOpen || Streak.IsOpen;

        public static GameUi Create(Transform parent, Camera camera, GameConfig config)
        {
            UiKit.Init(config);
            var go = new GameObject("UiCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<GameUi>();
            ui.worldCamera = camera;
            ui.canvasRect = (RectTransform)go.transform;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 15000;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            ui.EnsureEventSystem();

            ui.Glow = EdgeGlow.Create(ui.canvasRect);

            var safe = UiKit.Rect("SafeArea", ui.canvasRect);
            UiKit.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var buttonsBottom = config.BottomMarginRatio;
            var buttonsTop = buttonsBottom + config.ButtonsHeightRatio;
            ui.Hud = GameHud.Create(safe, config.HudHeightRatio, buttonsBottom, buttonsTop);

            var floatRect = UiKit.Rect("FloatingText", ui.canvasRect);
            UiKit.Stretch(floatRect);
            ui.FloatText = floatRect.gameObject.AddComponent<FloatingTextPool>();
            ui.FloatText.Build(floatRect, camera, 8);

            ui.Banner = LevelBanner.Create(ui.canvasRect);
            ui.Pause = PauseView.Create(ui.canvasRect);
            ui.Win = WinView.Create(ui.canvasRect);
            ui.Lose = LoseView.Create(ui.canvasRect);
            ui.Menu = MainMenuView.Create(ui.canvasRect);
            ui.Levels = LevelSelectView.Create(ui.canvasRect);
            ui.Profile = ProfileView.Create(ui.canvasRect);
            ui.Settings = SettingsView.Create(ui.canvasRect);
            ui.Streak = StreakView.Create(ui.canvasRect);
            ui.ProfileEdit = ProfileEditView.Create(ui.canvasRect);
            ui.Shop = ShopView.Create(ui.canvasRect);
            ui.Splash = SplashView.Create(ui.canvasRect);
            return ui;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(transform.parent, false);
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }
}
