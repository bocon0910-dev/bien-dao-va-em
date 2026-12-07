using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Đèn nhấp nháy đều (sin) – vd. ánh sáng dấu $ trên đầu ông Tư.
    [RequireComponent(typeof(Light2D))]
    public class LightPulse : MonoBehaviour
    {
        public float baseIntensity = 0.65f;
        public float amplitude = 0.2f;
        [Tooltip("Tốc độ (rad/giây).")]
        public float speed = 4f;
        Light2D l;
        void Awake() => l = GetComponent<Light2D>();
        void Update() => l.intensity = baseIntensity + amplitude * Mathf.Sin(Time.time * speed);
    }
}
