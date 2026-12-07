using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Tuyết rơi ở Đảo Băng: 2 lớp (object con SnowFar / SnowNear), mỗi lớp là MỘT PNG hạt tuyết lặp theo ô (ghép liền mép):
    /// Assets/Art/IceIsland/Snow/SnowFar.png, SnowNear.png – vẽ lại tay thoải mái (giữ cỡ là bội số của Tile).
    /// Code chỉ DI CHUYỂN 2 lớp: trượt theo gió / rơi xuống, đặt lại theo bội số ô quanh camera → luôn phủ kín màn hình.
    /// Đặt vào scene: menu BienDao/Đưa vào scene/Tuyết rơi (Đảo Băng). BeachGame → ô Snow trỏ tới object này.
    /// </summary>
    public class SnowFx : MonoBehaviour
    {
        [Tooltip("2 lớp tuyết: [0] xa (mờ, chậm), [1] gần (sáng, nhanh). Mỗi lớp là SpriteRenderer dùng PNG hạt tuyết.")]
        [SerializeField] SpriteRenderer[] layers = new SpriteRenderer[2];
        [Tooltip("Cạnh ô lặp của hình tuyết (px). Hình mỗi lớp phải là bội số của số này để ghép liền mép.")]
        [SerializeField] int tile = 96;
        [Tooltip("Tốc độ rơi từng lớp (px/giây).")]
        [SerializeField] float[] fallSpeed = { 9f, 17f };
        [Tooltip("Gió (px/giây, âm = thổi sang trái).")]
        [SerializeField] float wind = -4f;
        [Tooltip("Hệ số gió từng lớp (lớp xa trôi chậm hơn).")]
        [SerializeField] float[] windScale = { 0.6f, 1f };
        [Tooltip("Độ lắc ngang (px) của mỗi lớp.")]
        [SerializeField] float sway = 2f;
        [Tooltip("0 tắt · 1 thường · 2 bão tuyết (rơi nhanh gấp 2,6).")]
        [Range(0f, 2f)] public float intensity = 1f;

        Camera cam;
        readonly Vector2[] offset = new Vector2[2];

        public void Build(Camera camera, Material unlit)
        {
            cam = camera;
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] == null || layers[i].sprite == null) AssetLink.Missing("Snowfall → Layers [" + i + "] (SpriteRenderer + PNG tuyết)");
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime, t = Time.time, ppu = BeachLayout.PPU, T = tile;
            float k = Mathf.Lerp(1f, 2.6f, Mathf.Clamp01(intensity - 1f));
            Vector3 c = cam.transform.position * ppu;
            float halfW = cam.orthographicSize * cam.aspect * ppu, halfH = cam.orthographicSize * ppu;
            for (int i = 0; i < layers.Length && i < 2; i++)
            {
                var sr = layers[i];
                if (sr == null) continue;
                bool on = intensity > 0.01f;
                if (sr.enabled != on) sr.enabled = on;
                if (!on) continue;
                var o = offset[i];
                o.x = Mathf.Repeat(o.x + wind * k * (i < windScale.Length ? windScale[i] : 1f) * dt, T);
                o.y = Mathf.Repeat(o.y - (i < fallSpeed.Length ? fallSpeed[i] : 10f) * k * dt, T);
                offset[i] = o;
                float ox = o.x + Mathf.Round(Mathf.Sin(t * (0.7f + i * 0.3f) + i * 2f) * sway);
                float left = c.x - halfW, top = c.y + halfH;
                float L = ox + Mathf.Floor((left - ox) / T) * T;
                float Top = o.y + Mathf.Ceil((top - o.y) / T) * T;
                sr.transform.position = new Vector3(Mathf.Round(L) / ppu, Mathf.Round(Top) / ppu, 0f);
            }
        }
    }
}
