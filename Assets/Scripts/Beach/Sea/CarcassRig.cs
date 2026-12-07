using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Prefab một xác cá mập nổi (Assets/Prefabs/Sea/SharkCarcass.prefab): thân xác + các mũi lao găm trên xác.
    /// Hình từng khung lấy từ PredatorArtAsset; Tow chỉ đổi hình / vị trí / độ mờ.
    /// </summary>
    public class CarcassRig : SpriteRig
    {
        [Tooltip("Thân xác nổi ngửa bụng.")] public SpriteRenderer body;
        [Tooltip("Các mũi lao găm trên xác – muốn găm được nhiều hơn thì thêm con vào prefab rồi kéo vào đây.")]
        public SpriteRenderer[] stuck;
    }
}
