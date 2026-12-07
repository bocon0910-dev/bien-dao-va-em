using UnityEngine;
using Beach.Data;

namespace Beach
{
    /// <summary>
    /// VÙNG BIỂN LÁI THUYỀN của đảo (World/Sea/SeaArea) – hình thang ngược mở rộng dần ra khơi:
    ///  - Chọn object này: Scene view hiện viền vùng biển + vạch từng vùng, kéo các tay cầm để đổi (có Undo).
    ///    ◆ trắng ở đáy: tâm + đáy · ◆ ở góc đáy: bề ngang đáy · ◆ ở góc trên: độ xiên · ◆ vàng: mốc bến (0 m)
    ///    ● trên mỗi vạch vùng: mép xa của vùng đó (ghi vào file SeaZones của đảo).
    ///  - Không chọn: vẫn hiện viền mờ để biết biển tới đâu (tắt ở ô "Luôn hiện viền").
    /// Thuyền chỉ đi tới mép vùng mà loại thuyền đó cho phép; ra gần mép thì sóng đẩy lùi.
    /// Đổi lúc đang Play: thấy ngay (viền sóng dữ, chỗ thuyền bị đẩy lùi). Chỉnh lúc Play sẽ mất khi tắt Play – chỉnh lúc không Play để lưu.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    [AddComponentMenu("BienDao/Vùng biển (SeaArea)")]
    public class SeaArea : MonoBehaviour
    {
        [Header("Hình thang vùng biển (px bản đồ)")]
        [Tooltip("Trục giữa của vùng biển (x).")]
        public int centerX = 128;
        [Tooltip("Đáy hình thang (y) – cạnh sát đảo.")]
        public int bottomY = 200;
        [Tooltip("Nửa bề ngang ở đáy (px).")]
        [Min(10)] public int halfBottom = 450;
        [Tooltip("Độ xiên hai cạnh: đi ra xa 1 px thì nửa bề ngang rộng thêm bấy nhiêu px (0 = hình chữ nhật).")]
        [Range(0f, 2f)] public float slope = 0.51f;
        [Tooltip("Mốc 0 m (y) – chỗ neo thuyền. Mọi số mét (vùng, thanh máu thuyền) tính từ đây.")]
        public int portY = 102;

        [Header("Các vùng xa (theo loại thuyền)")]
        [Tooltip("File tên + mép xa từng vùng của đảo này (Resources/Data/SeaZones_*.asset).")]
        public SeaZoneSet zones;

        [Header("Hiển thị trong Scene view")]
        [Tooltip("Hiện viền mờ cả khi không chọn object này.")]
        public bool alwaysShow = true;
        public Color edgeColor = new Color(0.2f, 0.9f, 1f, 0.9f);
        public Color zoneColor = new Color(1f, 0.85f, 0.2f, 0.9f);

        void Awake() => Apply();

        public void Apply() => BeachLayout.ApplySea(centerX, bottomY, portY, halfBottom, slope);

        void OnValidate()
        {
            halfBottom = Mathf.Max(10, halfBottom);
            if (Application.isPlaying && isActiveAndEnabled) Apply();
        }

        // ---------- hình học (dùng cho tay cầm + viền) ----------
        public float HalfAt(float y) => halfBottom + slope * (bottomY - y);
        /// y (px bản đồ) của mép xa một vùng.
        public float ZoneY(int meters) => portY - BeachLayout.Px(meters);
        public int ZoneMeters(float y) => Mathf.RoundToInt((portY - y) / BeachLayout.PxPerMeter);
        public float TopY => zones != null && zones.zones.Length > 0 ? ZoneY(zones.zones[zones.zones.Length - 1].meters) : portY - 200;

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (!alwaysShow || UnityEditor.Selection.activeGameObject == gameObject) return;   // đang chọn: SeaAreaEditor vẽ bản đầy đủ
            var c = edgeColor; c.a *= 0.45f;
            DrawOutline(c, new Color(zoneColor.r, zoneColor.g, zoneColor.b, zoneColor.a * 0.35f));
        }

        public void DrawOutline(Color edge, Color zone)
        {
            float top = TopY;
            Vector3 bl = W(centerX - halfBottom, bottomY), br = W(centerX + halfBottom, bottomY);
            Vector3 tl = W(centerX - HalfAt(top), top), tr = W(centerX + HalfAt(top), top);
            Gizmos.color = edge;
            Gizmos.DrawLine(bl, tl); Gizmos.DrawLine(br, tr); Gizmos.DrawLine(bl, br);
            Gizmos.color = zone;
            if (zones != null)
                foreach (var z in zones.zones)
                {
                    float y = ZoneY(z.meters);
                    Gizmos.DrawLine(W(centerX - HalfAt(y), y), W(centerX + HalfAt(y), y));
                }
        }

        public static Vector3 W(float x, float y) { var v = BeachLayout.ToWorld(x, y); v.z = 0f; return v; }
#endif
    }
}
