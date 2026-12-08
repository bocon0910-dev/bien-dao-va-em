using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

namespace Beach.Data
{
    [CreateAssetMenu(fileName = "RodDatabase", menuName = "BienDao/Dữ liệu cần câu")]
    public class RodDatabase : ScriptableObject
    {
        [Tooltip("8 cần bán xu: 0-3 Đảo Dừa, 4-7 Đảo Băng; sau đó các cần mở bằng quảng cáo (Ad Unlock). Thứ tự = chỉ số trong file lưu → chỉ thêm vào CUỐI.")]
        public List<RodEntry> rods = DefaultRods();
        [Tooltip("Các cấp balo theo thứ tự nâng cấp.")]
        public List<BagEntry> bags = DefaultBags();

        // đọc qua ô Systems/Fishing → Rod Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Beach.Fishing.FishingController, RodDatabase> slot = new AssetLink.Slot<Beach.Fishing.FishingController, RodDatabase>(
            o => o.RodDb, "Systems/Fishing → Rod Database", AssetLink.EditorFile<RodDatabase>("Assets/Data/RodDatabase.asset"));
        static RodDatabase empty;

        /// File đang gán ở Systems/Fishing → Rod Database. Ô trống → lỗi đỏ + bộ số mặc định tạm để game không vỡ.
        public static RodDatabase Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<RodDatabase>();
        }

        public static List<RodEntry> DefaultRods()
        {
            return new List<RodEntry>
            {
            new RodEntry { name = "Cành cây", price = 0, power = 280f, luck = 0, zone = "Nước nông",
                grip = new Color32(70, 48, 32, 255), rod = new Color32(132, 92, 58, 255), tip = new Color32(150, 170, 90, 255), reel = new Color32(214, 196, 150, 255) },
            new RodEntry { name = "Cần thường", price = 1250, power = 560f, luck = 2, zone = "Biển khơi",
                grip = new Color32(40, 60, 90, 255), rod = new Color32(196, 214, 230, 255), tip = new Color32(236, 80, 70, 255), reel = new Color32(200, 206, 220, 255) },
            new RodEntry { name = "Cần chuyên nghiệp", price = 7450, power = 1120f, luck = 4, zone = "Biển sâu",
                grip = new Color32(150, 30, 40, 255), rod = new Color32(38, 36, 44, 255), tip = new Color32(220, 60, 60, 255), reel = new Color32(150, 156, 170, 255) },
            new RodEntry { name = "Cần vàng", price = 12750, power = 2240f, luck = 6, zone = "Vực thẳm",
                grip = new Color32(90, 40, 120, 255), rod = new Color32(236, 188, 70, 255), tip = new Color32(255, 244, 170, 255), reel = new Color32(255, 226, 120, 255) },
            new RodEntry { name = "Cần Gỗ Thông", price = 14400, power = 4480f, luck = 7, zone = "Hồ băng",
                grip = new Color32(80, 42, 28, 255), rod = new Color32(156, 82, 52, 255), tip = new Color32(96, 170, 96, 255), reel = new Color32(170, 118, 70, 255) },
            new RodEntry { name = "Cần Tuyết", price = 18800, power = 8960f, luck = 8, zone = "Vịnh Băng",
                grip = new Color32(62, 88, 146, 255), rod = new Color32(168, 194, 228, 255), tip = new Color32(110, 170, 236, 255), reel = new Color32(236, 244, 255, 255) },
            new RodEntry { name = "Cần Băng Giá", price = 26500, power = 17920f, luck = 9, zone = "Biển Tuyết",
                grip = new Color32(36, 86, 140, 255), rod = new Color32(120, 206, 246, 255), tip = new Color32(70, 200, 240, 255), reel = new Color32(100, 190, 240, 255) },
            new RodEntry { name = "Cần Truyền Thuyết", price = 38000, power = 35840f, luck = 10, zone = "Vực Giá",
                grip = new Color32(48, 40, 76, 255), rod = new Color32(104, 110, 156, 255), tip = new Color32(120, 255, 210, 255), reel = new Color32(240, 200, 90, 255) },
            new RodEntry { name = "Cần Tre Gió", price = 0, power = 700f, luck = 3, zone = "Biển khơi", adUnlock = true, adIsland = IslandId.Beach,
                grip = new Color32(96, 70, 40, 255), rod = new Color32(170, 190, 90, 255), tip = new Color32(120, 220, 120, 255), reel = new Color32(236, 220, 150, 255) },
            new RodEntry { name = "Cần Sương Mai", price = 0, power = 11000f, luck = 8, zone = "Vịnh Băng", adUnlock = true, adIsland = IslandId.Ice,
                grip = new Color32(70, 96, 150, 255), rod = new Color32(196, 222, 240, 255), tip = new Color32(170, 230, 255, 255), reel = new Color32(250, 252, 255, 255) },
            };
        }

        public static List<BagEntry> DefaultBags()
        {
            return new List<BagEntry>
            {
            new BagEntry { name = "Balo vải", price = 0, capacity = 10 },
            new BagEntry { name = "Balo da", price = 250, capacity = 15 },
            new BagEntry { name = "Balo leo núi", price = 1300, capacity = 20 },
            new BagEntry { name = "Balo thám hiểm", price = 2900, capacity = 30 },
            };
        }
    }
}
