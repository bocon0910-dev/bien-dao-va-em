using UnityEngine;

namespace Beach
{
    /// <summary>
    /// MỘT đoạn hội thoại = một file (Assets/Data/Dialogues/*.asset): ai nói, chân dung nào, các câu theo thứ tự.
    /// Câu dài tự xuống dòng; quá 3 dòng thì tự sang trang (chạm để tiếp).
    /// Kéo file vào ô hội thoại của hệ thống dùng nó (Quest Database → Welcome / Farewell, Systems/Lighthouse → Khai Dialogue…).
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue", menuName = "BienDao/Hội thoại")]
    public class DialogueAsset : ScriptableObject
    {
        [Tooltip("Tên hiện trên hộp thoại.")]
        public string speaker = "Thuyền trưởng";
        [Tooltip("Mã chân dung trong file Portraits (UI/…/DialogView → Portraits), vd. captain, khai.")]
        public string portraitId = "captain";
        [Tooltip("Các câu thoại, nói lần lượt.")]
        [TextArea(2, 4)] public string[] lines = new string[0];
    }
}
