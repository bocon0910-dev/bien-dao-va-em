using UnityEngine;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// MỘT nhiệm vụ = một file (Assets/Data/Quests/*.asset). Chuỗi nhiệm vụ = danh sách trong Quest Database
    /// (Systems/Quests → Quest Database), làm lần lượt từ trên xuống.
    /// "Kiểu" quyết định game đếm cái gì (luật chơi nằm trong code Quests.cs); file chỉ điền tên, biểu tượng, số lần, thưởng.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "BienDao/Nhiệm vụ")]
    public class QuestDef : ScriptableObject
    {
        [Tooltip("Mã nhiệm vụ – file lưu ghi theo mã này. Đặt một lần rồi ĐỪNG đổi (đổi = người chơi đang làm nhiệm vụ này bị lùi về chỗ cũ).")]
        public string key;
        [Tooltip("Game đếm gì cho nhiệm vụ này:\n" +
                 "Welcome = nói chuyện với thuyền trưởng · Catch = câu cá · Sell = bán cá · RodUpgrade = mua cần mới\n" +
                 "CatchOnBoat = câu trên thuyền · OwnBoat = có thuyền loại Arg · Harpoon = mua lao móc · Hunt = săn thú · UnlockIce = mở Đảo Băng")]
        public QuestKind kind;
        [Tooltip("Tên hiện trên thẻ nhiệm vụ.")]
        public string title;
        public QuestIcon icon;
        [Tooltip("Số lần cần (câu 5 con → 5). Nhiệm vụ kiểu \"có thứ gì\" để 1.")]
        [Min(1)] public int need = 1;
        [Tooltip("Chỉ dùng cho OwnBoat: loại thuyền (1 = thuyền máy, 2 = tàu cá lớn).")]
        public int arg;
        [Tooltip("Xu thưởng khi xong.")]
        [Min(0)] public int reward;

        public QuestKind Kind => kind;
        public string Title => title;
        public QuestIcon Icon => icon;
        public int Need => Mathf.Max(1, need);
        public int Arg => arg;
        public int Reward => reward;
    }
}
