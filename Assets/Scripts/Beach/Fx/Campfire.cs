using UnityEngine;

namespace Beach
{
    /// Lửa trại đặt trong scene: ngọn lửa = sprite sheet + Animator (clip Campfire_Flame), tàn lửa + khói = Particle System,
    /// ánh lửa = Light2D + FireFlicker. Component này chỉ báo vị trí lửa cho game (bóng người chơi đổ ra xa lửa).
    [DisallowMultipleComponent]
    public class Campfire : MonoBehaviour
    {
        void OnEnable() => CampfireFx.MapPos = BeachLayout.ToMap(transform.position);
    }
}
