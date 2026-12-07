using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Ánh lửa chập chờn: độ sáng = baseIntensity × (min + nhiễu × range), nhiễu trộn 2 tần số (chậm + nhanh).
    [RequireComponent(typeof(Light2D))]
    public class FireFlicker : MonoBehaviour
    {
        [Tooltip("Độ sáng gốc của đèn.")] public float baseIntensity = 1.35f;
        [Tooltip("Mức thấp nhất (tỉ lệ so với gốc).")] [Range(0f, 1f)] public float min = 0.82f;
        [Tooltip("Biên độ chập chờn (cộng thêm trên mức thấp nhất).")] [Range(0f, 1f)] public float range = 0.32f;
        [Tooltip("Tốc độ nhịp chậm.")] public float slowSpeed = 7f;
        [Tooltip("Tốc độ nhịp nhanh.")] public float fastSpeed = 19f;
        [Tooltip("Tỉ lệ nhịp chậm trong tổng (phần còn lại là nhịp nhanh).")] [Range(0f, 1f)] public float slowShare = 0.7f;

        Light2D l;
        void Awake() => l = GetComponent<Light2D>();

        void Update()
        {
            float t = Time.time;
            float n = Noise.Value1(t * slowSpeed, 50) * slowShare + Noise.Value1(t * fastSpeed, 51) * (1f - slowShare);
            l.intensity = baseIntensity * (min + n * range);
        }
    }
}
