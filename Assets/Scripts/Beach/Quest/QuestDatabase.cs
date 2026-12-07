using System.Collections.Generic;
using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Chuỗi nhiệm vụ = danh sách FILE nhiệm vụ (Assets/Data/Quests/*.asset), làm lần lượt từ trên xuống.
    /// Thêm / bỏ / đổi chỗ thoải mái: file lưu ghi nhiệm vụ đang làm theo Mã.
    /// Kèm 2 đoạn hội thoại của thuyền trưởng: chào lúc đầu game, lời kết khi xong hết.
    /// Game đọc file này qua ô Systems/Quests → Quest Database.
    /// </summary>
    [CreateAssetMenu(fileName = "QuestDatabase", menuName = "BienDao/Danh sách nhiệm vụ")]
    public class QuestDatabase : ScriptableObject
    {
        [Tooltip("Chuỗi nhiệm vụ theo thứ tự làm. Kéo file nhiệm vụ vào đây để đưa vào game; xoá khỏi đây để bỏ.")]
        public List<QuestDef> chain = new List<QuestDef>();

        [Header("Hội thoại thuyền trưởng")]
        [Tooltip("Lời chào đầu game (nhiệm vụ kiểu Welcome xong khi nói hết đoạn này).")]
        public DialogueAsset welcome;
        [Tooltip("Lời kết khi xong hết chuỗi nhiệm vụ.")]
        public DialogueAsset farewell;

        [Header("Chỉ để đọc file lưu bản cũ (đừng sửa)")]
        [Tooltip("File lưu bản cũ ghi nhiệm vụ theo SỐ THỨ TỰ. Danh sách này giữ đúng thứ tự cũ để đổi số → nhiệm vụ. Nhiệm vụ mới KHÔNG thêm vào đây.")]
        public List<QuestDef> legacyOrder = new List<QuestDef>();

        // đọc qua ô Systems/Quests → Quest Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<UI.QuestUI, QuestDatabase> slot = new AssetLink.Slot<UI.QuestUI, QuestDatabase>(
            o => o.QuestDb, "Systems/Quests → Quest Database", AssetLink.EditorFile<QuestDatabase>("Assets/Data/QuestDatabase.asset"));

        /// File đang gán ở Systems/Quests → Quest Database (null = ô trống, đã báo lỗi đỏ).
        public static QuestDatabase Load() => slot.Value;
    }
}
