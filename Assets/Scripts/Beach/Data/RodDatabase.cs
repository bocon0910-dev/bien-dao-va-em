using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

namespace Beach.Data
{
    [CreateAssetMenu(fileName = "RodDatabase", menuName = "BienDao/Dữ liệu cần câu")]
    public class RodDatabase : ScriptableObject
    {
        [Tooltip("8 cần: 0-3 Đảo Dừa, 4-7 Đảo Băng. Thứ tự = chỉ số trong file lưu → chỉ thêm vào CUỐI.")]
        public List<RodEntry> rods = DefaultRods();
        [Tooltip("Các cấp balo theo thứ tự nâng cấp.")]
        public List<BagEntry> bags = DefaultBags();

        static RodDatabase cached;

        public static RodDatabase Load()
        {
            if (cached == null) cached = Resources.Load<RodDatabase>("Data/RodDatabase");
            if (cached == null) cached = CreateInstance<RodDatabase>();
            if (cached.rods == null || cached.rods.Count == 0) cached.rods = DefaultRods();
            if (cached.bags == null || cached.bags.Count == 0) cached.bags = DefaultBags();
            return cached;
        }

        public static List<RodEntry> DefaultRods()
        {
            return new List<RodEntry>
            {
            new RodEntry { name = "Cành cây", price = 0, power = 280f, luck = 0, zone = "Nước nông" },
            new RodEntry { name = "Cần thường", price = 1250, power = 560f, luck = 2, zone = "Biển khơi" },
            new RodEntry { name = "Cần chuyên nghiệp", price = 7450, power = 1120f, luck = 4, zone = "Biển sâu" },
            new RodEntry { name = "Cần vàng", price = 12750, power = 2240f, luck = 6, zone = "Vực thẳm" },
            new RodEntry { name = "Cần Gỗ Thông", price = 28850, power = 4480f, luck = 7, zone = "Hồ băng" },
            new RodEntry { name = "Cần Tuyết", price = 5800, power = 8960f, luck = 8, zone = "Vịnh Băng" },
            new RodEntry { name = "Cần Băng Giá", price = 16500, power = 17920f, luck = 9, zone = "Biển Tuyết" },
            new RodEntry { name = "Cần Truyền Thuyết", price = 28000, power = 35840f, luck = 10, zone = "Vực Giá" },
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
