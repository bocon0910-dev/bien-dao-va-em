using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

namespace Beach.Data
{
    [CreateAssetMenu(fileName = "BoatDatabase", menuName = "BienDao/Dữ liệu thuyền")]
    public class BoatDatabase : ScriptableObject
    {
        [Tooltip("Các loại thuyền. Thứ tự = chỉ số trong file lưu → chỉ thêm vào CUỐI.")]
        public List<BoatEntry> boats = Defaults();

        // đọc qua ô Systems/Boat → Boat Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Beach.Boat, BoatDatabase> slot = new AssetLink.Slot<Beach.Boat, BoatDatabase>(
            o => o.BoatDb, "Systems/Boat → Boat Database", AssetLink.EditorFile<BoatDatabase>("Assets/Data/BoatDatabase.asset"));
        static BoatDatabase empty;

        /// File đang gán ở Systems/Boat → Boat Database. Ô trống → lỗi đỏ + bộ số mặc định tạm để game không vỡ.
        public static BoatDatabase Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<BoatDatabase>();
        }

        public static List<BoatEntry> Defaults()
        {
            return new List<BoatEntry>
            {
            new BoatEntry { name = "Thuyền chèo", price = 0, speed = 31f, fastSpeed = 45f, accel = 55f, maxHP = 100f,
                            bonus = 0f, maxZone = 1, iceZone = 0, halfLength = 15f, halfWidth = 7f, motor = false },
            new BoatEntry { name = "Thuyền máy", price = 3350, speed = 43f, fastSpeed = 64f, accel = 70f, maxHP = 220f,
                            bonus = 0.05f, maxZone = 2, iceZone = 1, halfLength = 30f, halfWidth = 13f, motor = true },
            new BoatEntry { name = "Tàu cá lớn", price = 6200, speed = 53f, fastSpeed = 78f, accel = 62f, maxHP = 400f,
                            bonus = 0.10f, maxZone = 3, iceZone = 1, halfLength = 54f, halfWidth = 22f, motor = true },
            new BoatEntry { name = "Tàu phá băng", price = 13350, speed = 50f, fastSpeed = 74f, accel = 58f, maxHP = 600f,
                            bonus = 0.15f, maxZone = 3, iceZone = 2, halfLength = 64f, halfWidth = 24f, motor = true },
            new BoatEntry { name = "Thuyền buồm", price = 0, speed = 46f, fastSpeed = 68f, accel = 72f, maxHP = 260f,
                            bonus = 0.06f, maxZone = 2, iceZone = 1, halfLength = 30f, halfWidth = 12f, motor = true, sail = true, adUnlock = true },
            };
        }
    }
}
