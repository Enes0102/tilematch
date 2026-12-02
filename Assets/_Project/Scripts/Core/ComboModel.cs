using System;

namespace Game.Core
{
    public sealed class ComboModel
    {
        private readonly float window;
        private int combo;
        private float remaining;

        public ComboModel(float window)
        {
            this.window = Math.Max(0.01f, window);
        }

        public int Combo => combo;
        public float Remaining => combo > 0 ? remaining : 0f;
        public float Remaining01 => combo > 0 ? Math.Min(1f, Math.Max(0f, remaining / window)) : 0f;

        public int RegisterMatch()
        {
            combo++;
            remaining = window;
            return combo;
        }

        public bool Tick(float deltaTime)
        {
            if (combo <= 0 || deltaTime <= 0f)
            {
                return false;
            }

            remaining -= deltaTime;
            if (remaining > 0f)
            {
                return false;
            }

            Reset();
            return true;
        }

        public void Reset()
        {
            combo = 0;
            remaining = 0f;
        }
    }
}
