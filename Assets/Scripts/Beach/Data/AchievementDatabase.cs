using System;
using System.Collections.Generic;
using UnityEngine;

namespace Beach.Data
{
    /// <summary>Tiến độ của thành tựu lấy từ đâu.</summary>
    public enum AchievementSource { Collection = 0, FishCaught = 1, HuntKills = 2 }

    [Serializable]
    public class AchievementEntry
    {
        [Tooltip("Tên loại thành tựu (hiện kèm số La Mã bậc).")]
        public string name;
        [Tooltip("Đơn vị tiến độ: loài / con.")]
        public string unit;
        [Tooltip("Lấy tiến độ từ: số loài trong album · số cá đã câu · số thú đã săn.")]
        public AchievementSource source;
        [Tooltip("Mốc cần đạt của 4 bậc I → IV.")]
        public int[] targets = new int[4];
        [Tooltip("Kim cương thưởng của 4 bậc.")]
        public int[] rewards = { 5, 10, 20, 50 };
    }

    /// <summary>
    /// Thành tựu: 3 loại × 4 bậc. THỨ TỰ 3 loại = chỉ số trong file lưu (ô "ach") → KHÔNG đổi chỗ, KHÔNG thêm / bớt.
    /// File mới tạo có sẵn đúng số cũ. Game đọc file này qua ô Systems/Achievements → Achievement Database.
    /// </summary>
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "BienDao/Thành tựu")]
    public class AchievementDatabase : ScriptableObject
    {
        [Tooltip("Đúng 3 loại, theo thứ tự lưu: 0 Nhà sưu tầm · 1 Bậc thầy câu cá · 2 Thợ săn thủy quái.")]
        public List<AchievementEntry> tracks = DefaultTracks();

        public static List<AchievementEntry> DefaultTracks()
        {
            return new List<AchievementEntry>
            {
                new AchievementEntry { name = "Nhà sưu tầm", unit = "loài", source = AchievementSource.Collection, targets = new[] { 5, 10, 20, 60 }, rewards = new[] { 5, 10, 20, 50 } },
                new AchievementEntry { name = "Bậc thầy câu cá", unit = "con", source = AchievementSource.FishCaught, targets = new[] { 20, 50, 200, 1000 }, rewards = new[] { 5, 10, 20, 50 } },
                new AchievementEntry { name = "Thợ săn thủy quái", unit = "con", source = AchievementSource.HuntKills, targets = new[] { 10, 20, 50, 100 }, rewards = new[] { 5, 10, 20, 50 } },
            };
        }

        // đọc qua ô Systems/Achievements → Achievement Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Beach.UI.AchievementUI, AchievementDatabase> slot = new AssetLink.Slot<Beach.UI.AchievementUI, AchievementDatabase>(
            o => o.AchievementDb, "Systems/Achievements → Achievement Database", AssetLink.EditorFile<AchievementDatabase>("Assets/Data/AchievementDatabase.asset"));
        static AchievementDatabase empty;

        /// File đang gán ở Systems/Achievements → Achievement Database. Ô trống → lỗi đỏ (một lần) + bộ số mặc định tạm.
        public static AchievementDatabase Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<AchievementDatabase>();
        }
    }
}
