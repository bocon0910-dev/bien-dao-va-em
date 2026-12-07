using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Ánh lửa chập chờn kiểu cộng sóng sin: độ sáng = baseIntensity + Σ biên độ × sin(t × tốc độ).
    /// Mặc định = công thức cũ của lửa đảo hải đăng: 0,8 + 0,15·sin(13t) + 0,08·sin(31t).
    [RequireComponent(typeof(Light2D))]
    public class SineFlicker : MonoBehaviour
    {
        [System.Serializable]
        public struct Wave
        {
            [Tooltip("Biên độ (cộng / trừ quanh độ sáng gốc).")] public float amplitude;
            [Tooltip("Tốc độ sóng (rad/giây).")] public float speed;
        }

        [Tooltip("Độ sáng trung bình.")] public float baseIntensity = 0.8f;
        [Tooltip("Các sóng sin cộng dồn.")] public Wave[] waves = { new Wave { amplitude = 0.15f, speed = 13f }, new Wave { amplitude = 0.08f, speed = 31f } };

        Light2D l;
        void Awake() => l = GetComponent<Light2D>();

        void Update()
        {
            float t = Time.time, v = baseIntensity;
            if (waves != null) foreach (var w in waves) v += w.amplitude * Mathf.Sin(t * w.speed);
            l.intensity = v;
        }
    }
}
