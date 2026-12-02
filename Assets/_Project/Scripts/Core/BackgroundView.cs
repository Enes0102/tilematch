using Game.UI;
using UnityEngine;

namespace Game.Core
{
    public sealed class BackgroundView : MonoBehaviour
    {
        private const int TextureWidth = 64;
        private const int TextureHeight = 256;

        private Camera targetCamera;
        private SpriteRenderer spriteRenderer;
        private Sprite sprite;
        private bool ownsSprite = true;
        private float lastSize;
        private float lastAspect;
        private const int BokehCount = 14;
        private Transform[] bokeh;
        private SpriteRenderer[] bokehRenderers;
        private Vector2[] bokehBase;
        private float[] bokehSpeed;
        private float[] bokehPhase;
        private float[] bokehSize;

        public void Build(Camera camera, GameConfig config)
        {
            targetCamera = camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = config.BackgroundMiddle;

            var art = UiArt.Get("bg_game");
            if (art != null)
            {
                // The artist's background already has its own bokeh and sparkles, so no extra effects are added.
                sprite = art;
                ownsSprite = false;
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = sprite;
                spriteRenderer.sortingOrder = -10000;
                lastSize = -1f;
                Fit();
                return;
            }

            var pixels = new Color32[TextureWidth * TextureHeight];
            for (var y = 0; y < TextureHeight; y++)
            {
                var v = (y + 0.5f) / TextureHeight;
                var baseColor = v > 0.5f
                    ? Color.Lerp(config.BackgroundMiddle, config.BackgroundTop, Mathf.SmoothStep(0f, 1f, (v - 0.5f) * 2f))
                    : Color.Lerp(config.BackgroundBottom, config.BackgroundMiddle, Mathf.SmoothStep(0f, 1f, v * 2f));
                for (var x = 0; x < TextureWidth; x++)
                {
                    var u = (x + 0.5f) / TextureWidth;
                    var left = Glow(u, v);
                    var right = Glow(1f - u, v);
                    var g = Mathf.Clamp01(left + right) * config.BackgroundGlowStrength;
                    pixels[y * TextureWidth + x] = Color.Lerp(baseColor, config.BackgroundGlow, g);
                }
            }

            var texture = SpriteFactory.MakeTexture(TextureWidth, TextureHeight, pixels);
            sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureWidth, TextureHeight), new Vector2(0.5f, 0.5f), 100f);
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = -10000;
            lastSize = -1f;
            Fit();
            BuildBokeh();
        }

        private void BuildBokeh()
        {
            bokeh = new Transform[BokehCount];
            bokehRenderers = new SpriteRenderer[BokehCount];
            bokehBase = new Vector2[BokehCount];
            bokehSpeed = new float[BokehCount];
            bokehPhase = new float[BokehCount];
            bokehSize = new float[BokehCount];
            var halfH = targetCamera.orthographicSize;
            var halfW = halfH * targetCamera.aspect;
            for (var i = 0; i < BokehCount; i++)
            {
                var go = new GameObject("Bokeh" + i);
                go.transform.SetParent(transform.parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = UiSprites.SoftCircle;
                sr.sortingOrder = -9000;
                var tint = Random.value < 0.5f ? Color.white : new Color(1f, 0.95f, 0.7f);
                tint.a = Random.Range(0.07f, 0.16f);
                sr.color = tint;
                bokehRenderers[i] = sr;
                bokeh[i] = go.transform;
                bokehBase[i] = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
                bokehSpeed[i] = Random.Range(0.12f, 0.35f);
                bokehPhase[i] = Random.Range(0f, 6.28f);
                bokehSize[i] = Random.Range(1.4f, 3.4f);
                var unit = bokehSize[i] / sr.sprite.bounds.size.x;
                go.transform.localScale = new Vector3(unit, unit, 1f);
            }
        }

        private void Update()
        {
            if (bokeh == null || targetCamera == null)
            {
                return;
            }

            var halfH = targetCamera.orthographicSize + 2f;
            var halfW = targetCamera.orthographicSize * targetCamera.aspect;
            var camPos = targetCamera.transform.position;
            var time = Time.time;
            for (var i = 0; i < bokeh.Length; i++)
            {
                var y = Mathf.Repeat(bokehBase[i].y + halfH + time * bokehSpeed[i], halfH * 2f) - halfH;
                var x = bokehBase[i].x + Mathf.Sin(time * 0.25f + bokehPhase[i]) * 0.6f;
                bokeh[i].position = new Vector3(camPos.x + Mathf.Clamp(x, -halfW - 1f, halfW + 1f), camPos.y + y, 0f);
            }
        }

        private static float Glow(float u, float v)
        {
            var d = Mathf.Sqrt((u / 0.75f) * (u / 0.75f) + (v / 0.3f) * (v / 0.3f));
            var g = Mathf.Clamp01(1f - d);
            return g * g;
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                return;
            }

            if (!Mathf.Approximately(lastSize, targetCamera.orthographicSize) || !Mathf.Approximately(lastAspect, targetCamera.aspect))
            {
                Fit();
            }
        }

        private void Fit()
        {
            lastSize = targetCamera.orthographicSize;
            lastAspect = targetCamera.aspect;
            var height = lastSize * 2f;
            var width = height * lastAspect;
            var camPos = targetCamera.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, 0f);
            var bounds = sprite.bounds.size;
            if (!ownsSprite)
            {
                // Keep the picture's proportions and cover the whole view.
                var cover = Mathf.Max(width / bounds.x, height / bounds.y) * 1.02f;
                transform.localScale = new Vector3(cover, cover, 1f);
                return;
            }

            transform.localScale = new Vector3(width * 1.02f / bounds.x, height * 1.02f / bounds.y, 1f);
        }

        private void OnDestroy()
        {
            if (bokeh != null)
            {
                for (var i = 0; i < bokeh.Length; i++)
                {
                    if (bokeh[i] != null)
                    {
                        Destroy(bokeh[i].gameObject);
                    }
                }
            }

            if (ownsSprite)
            {
                SpriteFactory.Release(sprite);
            }

            sprite = null;
        }
    }
}
