using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Đom đóm lượn trên bãi cỏ.
    public class Firefly : MonoBehaviour
    {
        public Vector2 home;
        public float seed;
        SpriteRenderer sr;

        void Awake() => sr = GetComponent<SpriteRenderer>();

        float acc;

        void Update()
        {
            // đom đóm chỉ lượn quanh nhà (±20 px): xa camera thì đứng yên
            if (!sr.isVisible && Time.frameCount > 2) return;
            acc += Time.deltaTime;
            if (acc < 1f / 30f) return;
            acc = 0f;
            float t = Time.time * 0.35f + seed;
            float x = home.x + Mathf.Sin(t * 1.3f) * 14f + Mathf.Sin(t * 2.9f + seed) * 5f;
            float y = home.y + Mathf.Cos(t * 1.1f + seed * 0.5f) * 8f + Mathf.Sin(t * 3.3f) * 3f;
            transform.position = BeachLayout.ToWorld(x, y);
            float blink = Mathf.Sin(Time.time * (1.4f + seed * 0.07f) + seed * 3f);
            var c = sr.color; c.a = Mathf.Clamp01(blink * 1.6f + 0.2f); sr.color = c;
            sr.sortingOrder = BeachLayout.Order(y) + 40;
        }
    }
}
