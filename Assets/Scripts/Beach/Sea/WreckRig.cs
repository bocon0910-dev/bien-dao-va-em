using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Prefab xác tàu đắm (Assets/Prefabs/Sea/Wreck.prefab): thân tàu + rương + vòng vàng nhặt kho báu.
    /// SeaWonders chỉ đổi hình / vị trí / bật tắt; vật liệu và thứ tự vẽ chỉnh ngay trong prefab.
    /// </summary>
    public class WreckRig : SpriteRig
    {
        [Tooltip("Thân tàu đắm.")] public SpriteRenderer wreck;
        [Tooltip("Rương kho báu (nhấp nháy đóng, mở khi nhặt).")] public SpriteRenderer chest;
        [Tooltip("Vòng vàng quanh rương – dùng vật liệu Unlit để sáng cả lúc tối trời.")] public SpriteRenderer ring;
    }
}
