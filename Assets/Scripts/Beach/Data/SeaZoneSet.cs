using System;
using UnityEngine;

namespace Beach.Data
{
    /// <summary>
    /// CÁC VÙNG BIỂN của một đảo (Assets/Resources/Data/SeaZones_Beach.asset, SeaZones_Ice.asset):
    /// tên vùng + mép xa (mét tính từ bến). Thuyền nào đi tới vùng nào: BienDao/Dữ liệu/Mở dữ liệu thuyền.
    /// Chỉnh số trong Inspector, hoặc chọn World/Sea/SeaArea rồi kéo vạch vùng trong Scene view.
    /// KHÔNG đổi SỐ LƯỢNG vùng: cá, thuyền, album đều đánh số theo vùng.
    /// Tạo file: menu BienDao/Đưa vào scene/Vùng biển (khung lái thuyền).
    /// </summary>
    [CreateAssetMenu(fileName = "SeaZones", menuName = "BienDao/Vùng biển của một đảo")]
    public class SeaZoneSet : ScriptableObject
    {
        public const string BeachFile = "Assets/Resources/Data/SeaZones_Beach.asset", IceFile = "Assets/Resources/Data/SeaZones_Ice.asset";

        [Serializable]
        public class Zone
        {
            [Tooltip("Tên hiện trên thanh máu thuyền, album, nhiệm vụ.")]
            public string name;
            [Tooltip("Mép xa của vùng: số mét tính từ bến (chưa cộng Meter Offset). Phải tăng dần từ vùng đầu tới vùng cuối.")]
            [Min(10)] public int meters;
        }

        [Tooltip("Số mét cộng thêm khi HIỂN THỊ (biển băng nối tiếp biển Đảo Dừa: 7.500). Không đổi khoảng cách thật.")]
        public int meterOffset;
        [Tooltip("Từ gần bờ ra xa. Không đổi số lượng vùng.")]
        public Zone[] zones = new Zone[0];

        [NonSerialized] string[] names;
        [NonSerialized] int[] limits;

        public string[] Names { get { if (names == null) Cache(); return names; } }
        public int[] Limits { get { if (limits == null) Cache(); return limits; } }

        void Cache()
        {
            int n = zones != null ? zones.Length : 0;
            names = new string[n]; limits = new int[n];
            for (int i = 0; i < n; i++) { names[i] = zones[i].name; limits[i] = zones[i].meters; }
        }

        /// Gọi sau khi sửa zones bằng code / tay cầm Scene view để Names / Limits đọc lại.
        public void MarkChanged() { names = null; limits = null; }
        void OnValidate() => MarkChanged();                    // chỉnh trong Inspector (kể cả lúc Play) → đọc lại

        /// Bộ tạm khi ô trống (đã báo lỗi đỏ): một vùng, để game không vỡ.
        public static SeaZoneSet Placeholder()
        {
            var s = CreateInstance<SeaZoneSet>();
            s.zones = new[] { new Zone { name = "Biển", meters = 750 } };
            return s;
        }
    }
}
