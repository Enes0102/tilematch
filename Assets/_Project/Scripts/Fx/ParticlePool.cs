using Game.Core;
using Game.UI;
using UnityEngine;

namespace Game.Fx
{
    public sealed class ParticlePool : MonoBehaviour
    {
        private struct Particle
        {
            public bool Active;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Rotation;
            public float RotationSpeed;
            public float Life;
            public float MaxLife;
            public float Size;
            public float Gravity;
            public float Drag;
            public float Flutter;
            public float Aspect;
            public Color Color;
        }

        private static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.6f, 0.18f), new Color(1f, 0.84f, 0.29f), new Color(0.61f, 0.89f, 0.68f),
            new Color(0.31f, 0.7f, 0.94f), new Color(1f, 0.45f, 0.6f), new Color(0.65f, 0.48f, 0.95f), new Color(1f, 1f, 1f)
        };

        private Particle[] items;
        private SpriteRenderer[] renderers;
        private int cursor;
        private int sortingOrder;

        public void Build(int count, int order)
        {
            sortingOrder = order;
            items = new Particle[count];
            renderers = new SpriteRenderer[count];
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("P" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = order;
                sr.enabled = false;
                renderers[i] = sr;
            }
        }

        private int Acquire()
        {
            for (var n = 0; n < items.Length; n++)
            {
                var i = (cursor + n) % items.Length;
                if (!items[i].Active)
                {
                    cursor = (i + 1) % items.Length;
                    return i;
                }
            }

            var oldest = cursor;
            cursor = (cursor + 1) % items.Length;
            return oldest;
        }

        public void Clear()
        {
            if (items == null)
            {
                return;
            }

            for (var i = 0; i < items.Length; i++)
            {
                items[i].Active = false;
                renderers[i].enabled = false;
            }
        }

        /// <summary>
        /// A particle is switched on between two Update calls, so it would be drawn once with whatever the renderer last had
        /// (a white full-size disc at the world origin on first use). Start it invisible at its spawn point instead.
        /// </summary>
        private static void Prepare(SpriteRenderer renderer, Vector3 position)
        {
            renderer.transform.position = position;
            renderer.transform.localScale = Vector3.zero;
            renderer.color = new Color(1f, 1f, 1f, 0f);
        }

        public void Burst(Vector3 position, Color baseColor, int count, float speed, float size)
        {
            for (var n = 0; n < count; n++)
            {
                var i = Acquire();
                var angle = Random.value * Mathf.PI * 2f;
                var s = speed * Random.Range(0.55f, 1.25f);
                var star = Random.value < 0.6f;
                var tint = Random.value < 0.25f ? Color.Lerp(baseColor, Color.white, 0.6f) : Color.Lerp(baseColor, new Color(1f, 0.9f, 0.4f), Random.Range(0f, 0.35f));
                tint.a = 1f;
                items[i] = new Particle
                {
                    Active = true,
                    Position = position,
                    Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * s,
                    Rotation = Random.Range(0f, 360f),
                    RotationSpeed = Random.Range(-360f, 360f),
                    Life = 0f,
                    MaxLife = Random.Range(0.45f, 0.8f),
                    Size = size * Random.Range(0.6f, 1.2f) * (star ? 1f : 0.6f),
                    Gravity = -7f,
                    Drag = 2.6f,
                    Flutter = 0f,
                    Aspect = 1f,
                    Color = tint
                };
                renderers[i].sprite = star ? UiSprites.Star : UiSprites.Circle;
                Prepare(renderers[i], position);
                renderers[i].enabled = true;
            }
        }

        public void Confetti(Vector3 center, float width, float top, int count)
        {
            for (var n = 0; n < count; n++)
            {
                var i = Acquire();
                items[i] = new Particle
                {
                    Active = true,
                    Position = new Vector3(center.x + Random.Range(-width * 0.5f, width * 0.5f), top + Random.Range(0f, 3f), 0f),
                    Velocity = new Vector3(Random.Range(-1.5f, 1.5f), -Random.Range(2f, 6f), 0f),
                    Rotation = Random.Range(0f, 360f),
                    RotationSpeed = Random.Range(-420f, 420f),
                    Life = 0f,
                    MaxLife = Random.Range(2.4f, 3.6f),
                    Size = Random.Range(0.28f, 0.5f),
                    Gravity = -1.2f,
                    Drag = 1.1f,
                    Flutter = Random.Range(4f, 9f),
                    Aspect = 0.55f,
                    Color = ConfettiColors[Random.Range(0, ConfettiColors.Length)]
                };
                renderers[i].sprite = UiSprites.Confetti;
                Prepare(renderers[i], items[i].Position);
                renderers[i].enabled = true;
            }
        }

        private void Update()
        {
            if (items == null)
            {
                return;
            }

            var dt = Time.deltaTime;
            for (var i = 0; i < items.Length; i++)
            {
                if (!items[i].Active)
                {
                    continue;
                }

                ref var p = ref items[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife)
                {
                    p.Active = false;
                    renderers[i].enabled = false;
                    continue;
                }

                var u = p.Life / p.MaxLife;
                p.Velocity.y += p.Gravity * dt;
                p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Position += p.Velocity * dt;
                p.Rotation += p.RotationSpeed * dt;

                var pop = Ease.OutBack(Mathf.Clamp01(u * 6f));
                var fade = u < 0.55f ? 1f : 1f - (u - 0.55f) / 0.45f;
                var sprite = renderers[i].sprite;
                var baseUnit = sprite != null ? sprite.bounds.size.x : 1f;
                var scale = p.Size / baseUnit * pop * (p.Flutter > 0f ? 1f : Mathf.Lerp(1f, 0.2f, u * u));
                var flutter = p.Flutter > 0f ? Mathf.Abs(Mathf.Cos(p.Life * p.Flutter)) : 1f;

                var t = renderers[i].transform;
                t.position = p.Position;
                t.rotation = Quaternion.Euler(0f, 0f, p.Rotation);
                t.localScale = new Vector3(scale, scale * p.Aspect * (p.Flutter > 0f ? flutter + 0.15f : 1f), 1f);
                var c = p.Color;
                c.a = fade;
                renderers[i].color = c;
            }
        }
    }
}
