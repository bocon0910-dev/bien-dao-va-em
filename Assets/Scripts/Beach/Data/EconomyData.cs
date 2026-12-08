using UnityEngine;

namespace Beach.Data
{
    /// <summary>
    /// Số liệu kinh tế của game (giá lao móc, mở Đảo Băng, thủy cung, tiền khởi đầu, công thức lao…).
    /// Giá cần câu / balo nằm ở RodDatabase, giá thuyền ở BoatDatabase, thưởng nhiệm vụ ở từng file nhiệm vụ.
    /// File mới tạo có sẵn đúng số cũ của game. Game đọc file này qua ô Systems/Shop → Economy Data.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyData", menuName = "BienDao/Kinh tế")]
    public class EconomyData : ScriptableObject
    {
        [Header("Tiền")]
        [Tooltip("Số xu lúc bắt đầu chơi mới.")]
        public int startMoney = 30;
        [Tooltip("Bản build thử nghiệm (define BIENDAO_TEST): số xu tối thiểu có sẵn mỗi lần mở game.")]
        public int testMoney = 100000;

        [Header("Lao móc")]
        [Tooltip("Giá mua lao móc (≈ 3 con Biển khơi).")]
        public int harpoonPrice = 1300;
        [Tooltip("Tên 3 chỉ số nâng cấp lao: Sức mạnh, Tầm ném, Tốc độ ném.")]
        public string[] harpoonStatNames = { "Sức mạnh", "Tầm ném", "Tốc độ ném" };
        [Tooltip("Giá nâng cấp lên cấp 1 của từng chỉ số (làm tròn cho dễ đọc). Nâng hết 3 chỉ số ≈ 33.000.")]
        public float[] harpoonBase = { 60f, 50f, 55f };
        [Tooltip("Mỗi cấp giá nhân thêm hệ số này.")]
        public float[] harpoonGrowth = { 1.6f, 1.55f, 1.6f };
        [Tooltip("Sát thương mỗi phát = gốc + mỗi cấp × bước (12 → 30).")]
        public float harpoonDamageBase = 12f, harpoonDamagePerLevel = 1.8f;
        [Tooltip("Tầm ném (px) = gốc + mỗi cấp × bước (70 → 110).")]
        public float harpoonRangeBase = 70f, harpoonRangePerLevel = 4f;
        [Tooltip("Giây giữa hai lần ném = gốc − mỗi cấp × bước (1.2 → 0.5).")]
        public float harpoonCooldownBase = 1.2f, harpoonCooldownPerLevel = 0.07f;

        [Header("Mở tuyến Đảo Băng")]
        [Tooltip("Số loài cá phải câu được trong album.")]
        public int iceSpeciesNeeded = 30;
        [Tooltip("Phí mở tuyến (≈ 20 con Vực thẳm).")]
        public int iceUnlockPrice = 48800;

        [Header("Thủy cung")]
        [Tooltip("Giá xây thủy cung Đảo Dừa.")]
        public int aquariumPriceBeach = 12750;
        [Tooltip("Giá xây thủy cung Đảo Băng.")]
        public int aquariumPriceIce = 69000;

        [Header("Cá đảm bảo mở màn")]
        [Tooltip("Sau khi kéo được ngần này con thì lần cắn kế là Cực hiếm (Cá Ngừ Vây Vàng). Con hướng dẫn tính là 1.")]
        public int starterEpicAt = 4;
        [Tooltip("Sau ngần này con thì lần cắn kế là Huyền thoại (Cá Đèn Lồng).")]
        public int starterLegendAt = 5;

        // đọc qua ô Systems/Shop → Economy Data (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Beach.UI.ShopUI, EconomyData> slot = new AssetLink.Slot<Beach.UI.ShopUI, EconomyData>(
            o => o.EconomyDb, "Systems/Shop → Economy Data", AssetLink.EditorFile<EconomyData>("Assets/Data/EconomyData.asset"));
        static EconomyData empty;

        /// File đang gán ở Systems/Shop → Economy Data. Ô trống → lỗi đỏ (một lần) + bộ số mặc định tạm để game không vỡ.
        public static EconomyData Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<EconomyData>();
        }
    }
}
