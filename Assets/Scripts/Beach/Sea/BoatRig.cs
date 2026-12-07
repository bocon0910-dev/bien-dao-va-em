using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// <summary>
    /// Prefab thuyền người chơi (Assets/Prefabs/Sea/BoatRig.prefab): mọi lớp hình + 3 đèn Light2D mà Boat điều khiển.
    /// Chỉ có một thuyền nên không cần pool – Boat.Build() Instantiate một lần. Hình từng khung vẫn lấy từ BoatArtAsset.
    /// </summary>
    public class BoatRig : MonoBehaviour
    {
        [Header("Thân thuyền")]
        [Tooltip("Thân thuyền chèo / hình tổng.")] public SpriteRenderer hull;
        [Tooltip("Cầu ván bắc từ bến ra mạn thuyền to.")] public SpriteRenderer plank;
        [Tooltip("Các lát thân thuyền (thuyền máy cắt theo độ cao). Cần ít nhất BeachArt.MaxSlices.")] public SpriteRenderer[] slices;
        [Tooltip("Lớp phát sáng (unlit) của từng lát thân. Cần ít nhất BeachArt.MaxSlices.")] public SpriteRenderer[] glowSlices;
        [Tooltip("Người ngồi chèo / ngồi trên thuyền.")] public SpriteRenderer rower;

        [Header("Biểu tượng trên đầu")]
        [Tooltip("Icon Ra khơi / Cập bến / Sửa.")] public SpriteRenderer badge;
        [Tooltip("Dòng nhắc sóng lớn.")] public SpriteRenderer warning;
        [Tooltip("Số sát thương bay lên khi bị cắn.")] public SpriteRenderer damage;

        [Header("Hiệu ứng thuyền máy")]
        [Tooltip("Lớp phát sáng toàn thân (unlit).")] public SpriteRenderer glow;
        [Tooltip("Bọt ôm mũi.")] public SpriteRenderer bowWave;
        [Tooltip("Khói ống khói. Cần ít nhất ShipFx.MaxSmoke.")] public SpriteRenderer[] smoke;
        [Tooltip("Vệt bọt chân vịt. Cần ít nhất ShipFx.MaxFoam.")] public SpriteRenderer[] foam;

        [Header("Đèn hiệu")]
        [Tooltip("0 đỏ mạn trái, 1 xanh mạn phải, 2 trắng ấm đỉnh cột (Boat chỉ bật/tắt, đặt vị trí và độ sáng).")]
        public Light2D[] navLights;
    }
}
