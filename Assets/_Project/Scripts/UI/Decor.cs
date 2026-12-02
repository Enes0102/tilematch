using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>A set of decorative fruit tiles that bob and sway gently. Built from the game's own tile art.</summary>
    public sealed class FloatingCards : MonoBehaviour
    {
        private RectTransform[] cards = new RectTransform[0];
        private Vector2[] basePosition = new Vector2[0];
        private float[] phase = new float[0];
        private float[] speed = new float[0];
        private float[] tilt = new float[0];

        // x, y (reference units from the parent centre), size, resting tilt in degrees.
        public static readonly Vector4[] MenuSpots =
        {
            new Vector4(-330f, 930f, 170f, -14f), new Vector4(70f, 1010f, 140f, 9f), new Vector4(360f, 880f, 180f, 15f),
            new Vector4(-455f, 380f, 150f, 12f), new Vector4(455f, 330f, 160f, -11f),
            new Vector4(-460f, -180f, 170f, -10f), new Vector4(465f, -330f, 150f, 13f),
            new Vector4(-300f, -820f, 190f, 11f), new Vector4(40f, -930f, 150f, -8f), new Vector4(340f, -790f, 175f, -13f)
        };

        // Level select: the grid fills the middle, so cards sit around the title and the back button.
        public static readonly Vector4[] LevelSelectSpots =
        {
            new Vector4(-440f, 1020f, 150f, -14f), new Vector4(450f, 1000f, 160f, 13f),
            new Vector4(-455f, -840f, 150f, 12f), new Vector4(450f, -870f, 165f, -12f),
            new Vector4(-250f, -1060f, 130f, -8f), new Vector4(250f, -1080f, 120f, 9f)
        };

        // Around a result panel (relative to the panel centre).
        public static readonly Vector4[] PanelSpots =
        {
            new Vector4(-470f, 560f, 170f, -16f), new Vector4(470f, 520f, 160f, 15f),
            new Vector4(-480f, -560f, 160f, 13f), new Vector4(480f, -590f, 175f, -14f),
            new Vector4(-120f, -690f, 130f, -6f), new Vector4(160f, 700f, 120f, 8f)
        };

        public static FloatingCards Create(RectTransform parent, string name, Sprite baseSprite, IReadOnlyList<Sprite> faces, Vector4[] spots, Color tint, int faceOffset)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Stretch(root);
            var set = root.gameObject.AddComponent<FloatingCards>();
            set.cards = new RectTransform[spots.Length];
            set.basePosition = new Vector2[spots.Length];
            set.phase = new float[spots.Length];
            set.speed = new float[spots.Length];
            set.tilt = new float[spots.Length];

            for (var i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                var card = UiKit.Rect("Card" + i, root);
                UiKit.Place(card, new Vector2(0.5f, 0.5f), new Vector2(spot.z, spot.z), new Vector2(spot.x, spot.y));
                card.localRotation = Quaternion.Euler(0f, 0f, spot.w);

                var shadow = UiKit.Img(card, "Shadow", UiSprites.SoftShadow, new Color(0.02f, 0.18f, 0.12f, 0.35f));
                UiKit.Stretch(shadow.rectTransform, -22, -44, -22, 2);
                var tile = UiKit.Img(card, "Tile", baseSprite, tint, 1f, false);
                tile.preserveAspect = true;
                UiKit.Stretch(tile.rectTransform);
                var face = UiKit.Img(card, "Face", faces[((i * 5) + 1 + faceOffset) % faces.Count], tint, 1f, false);
                face.preserveAspect = true;
                UiKit.Place(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(spot.z * 0.68f, spot.z * 0.68f), new Vector2(0f, spot.z * 0.03f));

                set.cards[i] = card;
                set.basePosition[i] = new Vector2(spot.x, spot.y);
                set.phase[i] = i * 1.37f;
                set.speed[i] = 0.7f + (i % 4) * 0.17f;
                set.tilt[i] = spot.w;
            }

            return set;
        }

        private void Update()
        {
            var t = Time.unscaledTime;
            for (var i = 0; i < cards.Length; i++)
            {
                var wave = t * speed[i] + phase[i];
                cards[i].anchoredPosition = basePosition[i] + new Vector2(Mathf.Sin(wave * 0.7f) * 10f, Mathf.Sin(wave) * 22f);
                cards[i].localRotation = Quaternion.Euler(0f, 0f, tilt[i] + Mathf.Sin(wave * 0.9f) * 4f);
            }
        }
    }

    /// <summary>Makes a graphic glint: its alpha breathes between two values.</summary>
    public sealed class Twinkle : MonoBehaviour
    {
        public float Speed = 1.6f;
        public float Phase;
        public float Min = 0.15f;
        public float Max = 0.95f;

        private Image image;
        private RectTransform rect;
        private float baseScale = 1f;

        private void Awake()
        {
            image = GetComponent<Image>();
            rect = (RectTransform)transform;
        }

        private void Update()
        {
            // A hidden glint must not touch the canvas, or the whole canvas is rebuilt every frame for nothing.
            if (!image.enabled)
            {
                return;
            }

            var k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Speed + Phase);
            var color = image.color;
            color.a = Mathf.Lerp(Min, Max, k);
            image.color = color;
            var s = baseScale * Mathf.Lerp(0.7f, 1.1f, k);
            rect.localScale = new Vector3(s, s, 1f);
        }
    }

    /// <summary>Slowly turns a graphic, used for the sunburst behind the win panel.</summary>
    public sealed class Spinner : MonoBehaviour
    {
        public float DegreesPerSecond = 12f;

        private void Update()
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * DegreesPerSecond);
        }
    }
}
