using UnityEngine;

namespace Beach
{
    /// LỬA TRẠI KIỂU CŨ (đã bỏ): trước đây mô phỏng ngọn lửa + khói bằng code lúc chạy.
    /// Giờ chỉ còn là dấu để menu BienDao/Đưa vào scene/Lửa trại (PNG + Animator + hạt) tìm ra và chuyển sang kiểu mới
    /// (component Campfire). Không làm gì lúc chơi. Chuyển xong ở mọi scene thì xoá file này.
    [AddComponentMenu("")]
    public class CampfireFx : MonoBehaviour
    {
        void Awake() => Debug.LogError("[Beach] Lửa trại kiểu cũ (CampfireFx) ở " + gameObject.scene.name +
                                       " – chạy BienDao/Đưa vào scene/Lửa trại (PNG + Animator + hạt).", this);
    }
}
