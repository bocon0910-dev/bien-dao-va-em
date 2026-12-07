using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Tuyết rơi ở Đảo Băng: 2 lớp Particle System (object con SnowFar / SnowNear), đặt sẵn trong scene.
    /// Object Snowfall là con của Main Camera (đi theo camera), hạt mô phỏng ở không gian thế giới nên tuyết đứng yên so với đất.
    /// Mọi thông số (mật độ, gió, tốc độ rơi, cỡ hạt, màu) chỉnh thẳng trên 2 Particle System trong Inspector.
    /// Component này chỉ giữ 2 ô lớp + thanh trượt "Intensity" (0 tắt · 1 thường · 2 bão tuyết).
    /// Đặt vào scene: menu BienDao/Đưa vào scene/Hiệu ứng → Animation Clip + Particle (chạy ở Ice.unity). BeachGame → ô Snow trỏ tới object này.
    /// </summary>
    public class SnowFx : MonoBehaviour
    {
        [Tooltip("2 lớp tuyết: [0] xa (mờ, chậm), [1] gần (sáng, nhanh). Mỗi lớp là một Particle System.")]
        [SerializeField] ParticleSystem[] layers = new ParticleSystem[2];
        [Tooltip("0 tắt · 1 thường · 2 bão tuyết (rơi nhanh gấp 2,6).")]
        [Range(0f, 2f)] public float intensity = 1f;

        public void Build(Camera camera, Material unlit)
        {
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] == null) AssetLink.Missing("Snowfall → Layers [" + i + "] (Particle System tuyết)");
            Apply();
        }

        /// Áp thanh trượt Intensity lên 2 Particle System (tắt phát hạt / tăng tốc mô phỏng khi bão).
        public void Apply()
        {
            float k = Mathf.Lerp(1f, 2.6f, Mathf.Clamp01(intensity - 1f));
            bool on = intensity > 0.01f;
            foreach (var ps in layers)
            {
                if (ps == null) continue;
                var em = ps.emission; em.enabled = on;
                var main = ps.main; main.simulationSpeed = k;
            }
        }
    }
}
