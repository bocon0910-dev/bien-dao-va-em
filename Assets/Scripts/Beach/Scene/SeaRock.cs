using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Đá ngầm ngoài khơi: thuyền / cá mập / sóng nước tránh vòng tròn bán kính `radius` (px) quanh chân đá.
    /// Kéo đi đâu cũng được. Đổi cỡ: chỉnh radius + thay sprite bằng SeaRock_rN.png cùng cỡ (Assets/Art/CoconutIsland).
    public class SeaRock : MonoBehaviour
    {
        [Range(2f, 12f)] public float radius = 5f;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, radius / BeachLayout.PPU);
        }
    }
}
