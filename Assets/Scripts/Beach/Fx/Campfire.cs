using UnityEngine;

namespace Beach
{
    /// Lửa trại đặt trong scene: ngọn lửa = sprite sheet + Animator (clip Campfire_Flame), tàn lửa + khói = Particle System,
    /// ánh lửa = Light2D + FireFlicker. Component này chỉ báo vị trí lửa cho game (bóng người chơi đổ ra xa lửa).
    [DisallowMultipleComponent]
    public class Campfire : MonoBehaviour
    {
        /// Vị trí lửa trại đang cháy (px bản đồ) – bóng người chơi đổ ra xa lửa.
        /// Chưa có lửa nào bật thì dùng vị trí mặc định. KHÔNG gán sẵn bằng BeachLayout ở dòng khai báo: Unity dựng component
        /// trước Awake, lúc đó BeachLayout khởi tạo sẽ gọi Application.isPlaying (bị cấm) → hỏng BeachLayout cả phiên.
        public static Vector2 MapPos => pos ?? BeachLayout.FirePos;
        static Vector2? pos;

        void OnEnable() => pos = BeachLayout.ToMap(transform.position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPos() => pos = null;
    }
}
