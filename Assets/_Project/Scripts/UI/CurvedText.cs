using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Fits a text label to its place: it is centred on the glyphs themselves (both ways, so a font's odd line metrics cannot
    /// push it off centre) and, if <see cref="Curvature"/> is set, bent along an arch with the middle highest, like a ribbon.
    /// It works on the text mesh just before it is drawn, so it only costs something when the text actually changes.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CurvedText : MonoBehaviour
    {
        /// <summary>How fast the text drops away from the middle: the drop at distance d from the centre is Curvature x d x d (in canvas units). 0 = straight.</summary>
        public float Curvature;

        /// <summary>Extra shift up (positive) after centring, in canvas units.</summary>
        public float OffsetY;

        private TMP_Text text;

        private void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            text.OnPreRenderText += Warp;
            text.ForceMeshUpdate();
        }

        private void OnDisable()
        {
            if (text != null)
            {
                text.OnPreRenderText -= Warp;
            }
        }

        /// <summary>Applies new settings to text that is already on screen.</summary>
        public void Refresh()
        {
            if (text != null && isActiveAndEnabled)
            {
                text.ForceMeshUpdate();
            }
        }

        private void Warp(TMP_TextInfo info)
        {
            var count = info.characterCount;
            if (count == 0)
            {
                return;
            }

            var minX = float.MaxValue;
            var maxX = float.MinValue;
            var minY = float.MaxValue;
            var maxY = float.MinValue;
            for (var i = 0; i < count; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible)
                {
                    continue;
                }

                var v = info.meshInfo[c.materialReferenceIndex].vertices;
                var first = c.vertexIndex;
                minX = Mathf.Min(minX, v[first].x);
                maxX = Mathf.Max(maxX, v[first + 2].x);
                minY = Mathf.Min(minY, v[first].y);
                maxY = Mathf.Max(maxY, v[first + 2].y);
            }

            if (maxX <= minX)
            {
                return;
            }

            var shift = new Vector3(-(minX + maxX) * 0.5f, -(minY + maxY) * 0.5f + OffsetY, 0f);

            for (var i = 0; i < count; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible)
                {
                    continue;
                }

                var vertices = info.meshInfo[c.materialReferenceIndex].vertices;
                var first = c.vertexIndex;
                var middle = new Vector3((vertices[first].x + vertices[first + 2].x) * 0.5f + shift.x, (vertices[first].y + vertices[first + 2].y) * 0.5f + shift.y, 0f);
                var drop = -Curvature * middle.x * middle.x;
                var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan(-2f * Curvature * middle.x) * Mathf.Rad2Deg);
                for (var k = 0; k < 4; k++)
                {
                    var v = vertices[first + k] + shift;
                    v = rotation * (v - middle) + middle;
                    v.y += drop;
                    vertices[first + k] = v;
                }
            }
        }
    }
}

namespace Game.UI
{
    /// <summary>Remembers how strongly a ribbon's band arches, so other texts and icons laid on it can follow the same curve.</summary>
    public sealed class RibbonArch : MonoBehaviour
    {
        public float Curvature;

        /// <summary>How far the band drops at this distance from its centre (canvas units).</summary>
        public float DropAt(float distance)
        {
            return Curvature * distance * distance;
        }

        /// <summary>The slope of the band there, as an angle in degrees (positive = rising to the right).</summary>
        public float AngleAt(float distance)
        {
            return Mathf.Atan(-2f * Curvature * distance) * Mathf.Rad2Deg;
        }
    }
}
