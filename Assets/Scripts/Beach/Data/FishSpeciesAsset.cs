using UnityEngine;
using Beach.Fishing;

namespace Beach.Data
{
    /// <summary>
    /// MỘT LOÀI CÁ = MỘT FILE (Assets/Data/Fish/*.asset). Hình là PNG kéo thẳng vào ô "Hình".
    /// Thêm loài: Duplicate (Ctrl+D) một file có sẵn → đổi Mã + số liệu + kéo PNG → kéo file vào Systems/Fishing → Fish Database.
    /// Bỏ loài: xoá khỏi danh sách trong Fish Database. File lưu của người chơi ghi theo Mã nên không bị lệch.
    /// </summary>
    [CreateAssetMenu(fileName = "Ca_Moi", menuName = "BienDao/Loài cá mới", order = 0)]
    public class FishSpeciesAsset : ScriptableObject
    {
        [Header("Nhận diện")]
        [Tooltip("Mã cố định của loài (file lưu ghi theo mã này). Đặt một lần, đừng đổi sau khi đã phát hành. Không dấu, không cách, vd. ca_nuc.")]
        public string key;
        [Tooltip("Tên hiện trong game.")] public string displayName;

        [Header("Hình (kéo PNG vào)")]
        [Tooltip("Hình con cá, đầu quay sang PHẢI. PNG bất kỳ (Texture Type = Sprite, Filter = Point). Hiện đúng cỡ pixel của hình.")]
        public Sprite sprite;
        [Tooltip("Tuỳ chọn: lớp phát sáng vẽ đè lên (đèn của cá biển sâu). Cùng cỡ với Hình. Để trống nếu không có.")]
        public Sprite glow;

        [Header("Sống ở đâu, hiếm cỡ nào")]
        [Tooltip("Độ hiếm.")] public Rarity rarity;
        [FishZone] [Tooltip("Vùng sống (chọn theo tên vùng biển).")] public int zone;
        [Tooltip("Trọng số xuất hiện trong vùng (0 = không câu được, chỉ săn bằng lao).")] [Min(0f)] public float weight = 10f;

        [Header("Kích thước")]
        [Tooltip("Chiều dài nhỏ nhất (cm; cá đuối: sải cánh).")] [Min(0f)] public float minCm = 20f;
        [Tooltip("Chiều dài lớn nhất (cm).")] [Min(0f)] public float maxCm = 40f;
        [Tooltip("Cân nặng (kg) khi đạt chiều dài lớn nhất.")] [Min(0f)] public float kgAtMax = 1f;

        [Header("Câu & giá")]
        [Tooltip("Số giây để bấm KÉO sau khi cá cắn.")] public float biteWindow = 1f;
        [Tooltip("Giá bán = Min Price + Price Per Kg × kg.")] public int minPrice = 10;
        [Tooltip("Giá thêm mỗi kg.")] public float pricePerKg = 20f;
        [Tooltip("Sức kéo ở cỡ trung bình. 0 = mặc định theo độ hiếm (40/60/90/140/200).")] public float strength;
        [Tooltip("Cá khổng lồ (cần cần khoẻ, hay gặp ở nước sâu).")] public bool giant;
        [Tooltip("> 0: thú săn bằng lao (không câu được), giá bán gốc theo loài.")] public int huntPrice;

        [Header("Album")]
        [TextArea(2, 4)] [Tooltip("Câu giới thiệu trong album.")] public string info;

        void OnValidate()
        {
            if (zone < 0) zone = 0;
            if (maxCm < minCm) maxCm = minCm;
            if (!string.IsNullOrEmpty(key)) key = key.Trim().ToLowerInvariant().Replace(' ', '_');
        }
    }

    /// Ô "vùng" hiện thành danh sách tên vùng (Đảo Dừa 0..3 · Hồ băng · Đảo Băng) thay vì con số.
    public class FishZoneAttribute : PropertyAttribute { }
}
