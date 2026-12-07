using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Làm sprite phát sáng / Light2D chập chờn.
    public class Flicker : MonoBehaviour
    {
        public SpriteRenderer target;
        public Light2D light2D;
        public float minAlpha = 0.75f, maxAlpha = 1f;
        public float speed = 8f;
        public int seed;
        float baseIntensity = -1, acc;

        void Update()
        {
            // ngoài màn hình thì thôi; trong màn hình cập nhật 30 lần/giây là đủ cho ánh lửa
            if (target != null && !target.isVisible) return;
            acc += Time.deltaTime;
            if (acc < 1f / 30f) return;
            acc = 0f;
            float n =Noise.Value1(Time.time * speed, seed) * 0.75f + Noise.Value1(Time.time * speed * 2.7f, seed + 1) * 0.25f;
            float k = Mathf.Lerp(minAlpha, maxAlpha, n);
            if (target != null)
            {
                var c = target.color; c.a = k; target.color = c;
            }
            if (light2D != null)
            {
                if (baseIntensity < 0) baseIntensity = light2D.intensity;
                light2D.intensity = baseIntensity * k;
            }
        }
    }
}
