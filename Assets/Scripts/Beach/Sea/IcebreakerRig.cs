using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// <summary>
    /// Tàu phá băng neo ở bến (World/Icebreaker): chỉ giữ ô tham chiếu tới các lát thân, lát đèn và 2 đèn.
    /// FerryUI điều khiển nhấp nhô / khung hình; hình, vật liệu, màu đèn chỉnh ngay trong Inspector.
    /// </summary>
    public class IcebreakerRig : MonoBehaviour
    {
        [Tooltip("Các lát thân tàu (đã nhận ánh sáng), thứ tự từ lát đầu tới lát cuối của ShipArtAsset.")] public SpriteRenderer[] slices;
        [Tooltip("Các lát đèn hành trình / cửa sổ (không nhận ánh sáng), cùng số lượng và thứ tự với lát thân.")] public SpriteRenderer[] glows;
        [Tooltip("Đèn cột buồm của tàu.")] public Light2D lamp;
        [Tooltip("Ánh đèn boong / cửa sổ.")] public Light2D deck;
    }
}
