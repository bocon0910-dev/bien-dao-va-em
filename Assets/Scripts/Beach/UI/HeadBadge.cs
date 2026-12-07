using UnityEngine;

namespace Beach.UI
{
    /// Icon nhỏ trên đầu nhân vật (cần câu, balo, bán cá, nâng cấp, lái thuyền…) – nằm trong prefab Player (con "Badge").
    /// Hệ thống nào muốn hiện icon thì gọi HeadBadge.Show("id") MỖI khung hình; không ai gọi thì icon ẩn.
    /// Hình từng loại (thường / sáng) chỉnh trong Inspector; nhịp nhảy lên xuống = clip "Badge_Bob" (Animator).
    public class HeadBadge : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            [Tooltip("Mã loại icon (hệ thống gọi Show với mã này).")] public string id;
            public Sprite normal;
            [Tooltip("Khung sáng (nhấp nháy xen kẽ).")] public Sprite glow;
        }

        public static HeadBadge Instance { get; private set; }

        public SpriteRenderer icon;
        public Kind[] kinds;
        [Tooltip("Số lần đổi thường ↔ sáng mỗi giây.")] public float glowRate = 2f;

        string want;
        int wantFrame = -1;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            Instance = this;
            if (icon != null) icon.enabled = false;
        }

        void OnDisable() { if (Instance == this) Instance = null; }

        /// Xin hiện icon `id` ở khung hình này. Trả false nếu Player chưa có Badge (hệ thống tự vẽ icon cũ).
        public static bool Show(string id)
        {
            var h = Instance;
            if (h == null || h.Find(id) == null) return false;
            h.want = id;
            h.wantFrame = Time.frameCount;
            return true;
        }

        Kind Find(string id)
        {
            if (kinds != null) foreach (var k in kinds) if (k != null && k.id == id) return k;
            return null;
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || icon == null) return;
            var k = wantFrame == Time.frameCount ? Find(want) : null;
            icon.enabled = k != null;
            if (k != null) icon.sprite = Mathf.FloorToInt(Time.time * glowRate) % 2 == 0 || k.glow == null ? k.normal : k.glow;
        }
    }
}
