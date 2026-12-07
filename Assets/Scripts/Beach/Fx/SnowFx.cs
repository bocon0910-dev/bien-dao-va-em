using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Tuyết rơi ở Đảo Băng: 2 lớp, mỗi lớp CHỈ 1 sprite (ảnh hạt tuyết lặp theo ô, ghép liền mép).
    /// Lớp trượt theo gió / rơi xuống và được đặt lại theo bội số ô quanh camera → luôn phủ kín màn hình,
    /// hạt tuyết neo theo thế giới nên đi lại vẫn thấy đúng chiều sâu. Rẻ: 2 vật thể, 2 lệnh vẽ.
    /// Intensity (0..2): 0 tắt, 1 thường, 2 bão tuyết (rơi nhanh hơn) – dùng cho biển băng sau này.
    /// </summary>
    public class SnowFx : MonoBehaviour
    {
        public static float Intensity = 1f;
        public static float Wind = -4f;            // px/giây, âm = thổi sang trái

        static readonly float[] FallSpeed = { 9f, 17f };
        Camera cam;
        readonly SpriteRenderer[] layers = new SpriteRenderer[2];
        readonly Vector2[] offset = new Vector2[2];

        public void Build(Camera camera, Material unlit)
        {
            cam = camera;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "SnowFar" : "SnowNear");
                go.transform.SetParent(transform, false);
                var sr = layers[i] = go.AddComponent<SpriteRenderer>();
                sr.sprite = BeachArt.SnowLayer(i);
                sr.sharedMaterial = unlit;
                sr.sortingOrder = 2800 + i;
            }
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime, t = Time.time, ppu = BeachLayout.PPU, T = BeachArt.SnowTile;
            float k = Mathf.Lerp(1f, 2.6f, Mathf.Clamp01(Intensity - 1f));
            Vector3 c = cam.transform.position * ppu;
            float halfW = cam.orthographicSize * cam.aspect * ppu, halfH = cam.orthographicSize * ppu;
            for (int i = 0; i < 2; i++)
            {
                bool on = Intensity > 0.01f;
                if (layers[i].enabled != on) layers[i].enabled = on;
                if (!on) continue;
                var o = offset[i];
                o.x = Mathf.Repeat(o.x + Wind * k * (i == 0 ? 0.6f : 1f) * dt, T);
                o.y = Mathf.Repeat(o.y - FallSpeed[i] * k * dt, T);
                offset[i] = o;
                float ox = o.x + Mathf.Round(Mathf.Sin(t * (0.7f + i * 0.3f) + i * 2f) * 2f);
                float left = c.x - halfW, top = c.y + halfH;
                float L = ox + Mathf.Floor((left - ox) / T) * T;
                float Top = o.y + Mathf.Ceil((top - o.y) / T) * T;
                layers[i].transform.position = new Vector3(Mathf.Round(L) / ppu, Mathf.Round(Top) / ppu, 0f);
            }
        }
    }
}
