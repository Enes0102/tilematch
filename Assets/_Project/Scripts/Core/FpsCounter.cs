using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A small frame-rate read-out for testing. It only appears when the page address contains "fps" (for example
    /// http://host:8080/?fps) or the game is started with the -fps argument.
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        private const float Interval = 0.5f;

        private float elapsed;
        private int frames;
        private float worst;
        private float total;
        private float window;
        private string text = "fps ...";
        private GUIStyle style;

        public static bool Wanted()
        {
            if (Application.absoluteURL != null && Application.absoluteURL.IndexOf("fps", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return Array.IndexOf(Environment.GetCommandLineArgs(), "-fps") >= 0;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            elapsed += dt;
            window += dt;
            frames++;
            worst = Mathf.Max(worst, dt);
            if (window < Interval)
            {
                return;
            }

            total = frames / window;
            text = string.Format("{0:0} fps   worst {1:0} ms   avg {2:0.0} ms", total, worst * 1000f, 1000f / Mathf.Max(1f, total));
            frames = 0;
            window = 0f;
            worst = 0f;
        }

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
            }

            style.fontSize = Mathf.Max(14, Screen.height / 38);
            var height = style.fontSize * 1.6f;
            var rect = new Rect(Screen.width * 0.02f, Screen.height * 0.012f, Screen.width * 0.96f, height);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, " " + text, style);
        }
    }
}
