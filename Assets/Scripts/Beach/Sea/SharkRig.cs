using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Prefab một con thú săn (Assets/Prefabs/Sea/Shark.prefab): các lớp hình mà Sharks điều khiển.
    /// Hình từng khung vẫn lấy từ PredatorArtAsset (PNG) – prefab chỉ quyết định vật liệu, thứ tự vẽ, số lao găm tối đa…
    /// Mũi tên cảnh báo ở mép màn hình là prefab riêng (SharkArrow) vì nó bám theo camera chứ không theo con cá.
    /// </summary>
    public class SharkRig : SpriteRig
    {
        [Tooltip("Thân bơi chìm dưới nước (bóng mờ).")] public SpriteRenderer shadow;
        [Tooltip("Thân nổi, vây cắt mặt nước.")] public SpriteRenderer fin;
        [Tooltip("Ngóc đầu khỏi mặt nước để cắn.")] public SpriteRenderer lunge;
        [Tooltip("Thanh máu trên đầu.")] public SpriteRenderer hp;
        [Tooltip("Lớp phụ: hải cẩu nhô đầu / orca nhảy vọt (loài khác không dùng).")] public SpriteRenderer extra;
        [Tooltip("Các mũi lao đang găm trên thân – muốn găm được nhiều hơn thì thêm con vào prefab rồi kéo vào đây.")]
        public SpriteRenderer[] stuck;
    }
}
