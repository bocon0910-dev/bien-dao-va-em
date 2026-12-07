using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// <summary>
    /// Prefab một phao đèn (Assets/Prefabs/Sea/Buoy.prefab): thân phao + đèn nháy (Unlit) + ánh sáng Light2D.
    /// SeaLife đặt chỗ, chọn hình đỏ / xanh và nhấp nháy; cường độ, bán kính ánh sáng chỉnh trong prefab.
    /// </summary>
    public class BuoyRig : SpriteRig
    {
        [Tooltip("Thân phao.")] public SpriteRenderer body;
        [Tooltip("Bóng đèn nháy trên đỉnh phao.")] public SpriteRenderer lamp;
        [Tooltip("Quầng sáng toả xuống mặt nước (kiểu Sprite).")] public Light2D light2D;
    }
}
