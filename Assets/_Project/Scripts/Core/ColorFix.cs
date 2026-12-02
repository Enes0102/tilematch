using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// UI and sprite vertex colours are not gamma-corrected by Unity in a Linear project, so a colour picked as
    /// (1, 0.6, 0.18) ends up pale on screen. Pass every authored colour through <see cref="Fix"/> right before it is
    /// assigned to a renderer or graphic. In a Gamma project this does nothing.
    /// </summary>
    public static class ColorFix
    {
        // Measured: plain vertex colours already display as authored in this project, so no correction is applied.
        public static bool NeedsFix => false;

        public static Color Fix(Color color)
        {
            if (!NeedsFix)
            {
                return color;
            }

            var linear = color.linear;
            linear.a = color.a;
            return linear;
        }
    }
}
