using UnityEngine;

namespace Beach.UI
{
    /// Hình màn loading đã xuất sẵn thành PNG (Assets/Art/UI/Loading): các khung cảnh câu cá + cảnh giơ từng loài cá lớn.
    /// Tạo bằng menu BienDao/Dựng lại (đã chạy)/Giao diện/9. Màn loading. Nằm trong Resources để tải nhanh lúc mở game.
    public class LoadingArtAsset : ScriptableObject
    {
        [System.Serializable]
        public class BigFish
        {
            [Tooltip("Dòng chữ hiện dưới cảnh, vd. \"Cá Kiếm · 1,2 m\".")]
            public string label;
            [Tooltip("Hai khung giơ cá (nhấp nháy lấp lánh).")]
            public Sprite[] lift;
        }

        [Tooltip("Phao nhấp nhô (4 khung).")] public Sprite[] idle;
        [Tooltip("Cá cắn (2 khung).")] public Sprite[] bite;
        [Tooltip("Giật cần (2 khung).")] public Sprite[] pull;
        [Tooltip("Các con cá lớn có thể được kéo lên (chọn ngẫu nhiên).")] public BigFish[] fish;

        static LoadingArtAsset cache;

        public static LoadingArtAsset Load()
        {
            if (cache == null) cache = Resources.Load<LoadingArtAsset>("UI/LoadingArt");
            return cache;
        }
    }
}
