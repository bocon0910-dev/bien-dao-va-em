using UnityEngine;

namespace Beach
{
    /// Hình phụ của thuyền đã xuất ra PNG (menu BienDao/Dựng lại (đã chạy)/Xuất hình thuyền): thuyền chèo 8 hướng, người ngồi,
    /// khói / bọt tàu máy, cầu ván, khuôn đèn. Tàu máy nằm riêng trong ShipArtAsset (tải khi cần).
    public class BoatArtAsset : ScriptableObject
    {
        [Tooltip("Thuyền chèo: [hướng * BoatFrames + khung] (8 hướng × 5 khung: 0 gác chèo, 1..4 khua chèo).")]
        public Sprite[] rowBoats;
        [Tooltip("Người ngồi thuyền: 4 hướng (Xuống, Lên, Phải, Trái).")]
        public Sprite[] seated;
        [Tooltip("Người ngồi phóng lao: [hướng * 2 + khung].")]
        public Sprite[] seatedThrow;
        [Tooltip("Khói ống khói tàu máy (4 cỡ).")]
        public Sprite[] smoke;
        [Tooltip("Bọt nước đuôi tàu (4 cỡ).")]
        public Sprite[] foam;
        [Tooltip("Khuôn đèn hai mạn (đỏ / xanh) và đèn cột.")]
        public Sprite sideLightCookie, mastLightCookie;

        [System.Serializable]
        public class Plank { public Sprite[] stages; }
        [Tooltip("Cầu ván từng loại thuyền: các nấc từ ngắn tới dài (bắc ra / thu về).")]
        public Plank[] planks;

        static readonly AssetLink.Slot<Boat, BoatArtAsset> slot = new AssetLink.Slot<Boat, BoatArtAsset>(
            o => o.BoatArt, "Systems/Boat → Boat Art", AssetLink.EditorFile<BoatArtAsset>("Assets/Resources/Boats/BoatArt.asset"));
        /// File đang gán ở Systems/Boat → Boat Art (null = ô trống, đã báo lỗi).
        public static BoatArtAsset Get => slot.Value;

        public Sprite[,] RowBoats()
        {
            int f = BeachArt.BoatFrames;
            var r = new Sprite[8, f];
            for (int d = 0; d < 8; d++) for (int k = 0; k < f; k++) r[d, k] = rowBoats[d * f + k];
            return r;
        }

        public Sprite[,] SeatedThrow()
        {
            var r = new Sprite[4, 2];
            for (int d = 0; d < 4; d++) for (int k = 0; k < 2; k++) r[d, k] = seatedThrow[d * 2 + k];
            return r;
        }

        public Sprite[] PlankStages(int type) =>
            planks != null && type >= 0 && type < planks.Length && planks[type] != null && planks[type].stages != null && planks[type].stages.Length > 0
                ? planks[type].stages : null;
    }
}
