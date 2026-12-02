using UnityEngine;

namespace Game.Fx
{
    public sealed class CameraShake : MonoBehaviour
    {
        private Vector3 home;
        private float amplitude;
        private float duration;
        private float elapsed;
        private bool active;

        private void Awake()
        {
            home = transform.position;
        }

        public void Shake(float shakeAmplitude, float shakeDuration)
        {
            if (!active)
            {
                home = transform.position;
            }

            amplitude = Mathf.Max(active ? amplitude * (1f - elapsed / duration) : 0f, shakeAmplitude);
            duration = shakeDuration;
            elapsed = 0f;
            active = true;
        }

        private void LateUpdate()
        {
            if (!active)
            {
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                active = false;
                transform.position = home;
                return;
            }

            var k = 1f - elapsed / duration;
            var offset = Random.insideUnitCircle * (amplitude * k * k);
            transform.position = home + new Vector3(offset.x, offset.y, 0f);
        }
    }
}
