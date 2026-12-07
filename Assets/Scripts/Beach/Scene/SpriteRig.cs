using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Gốc của một prefab gồm nhiều SpriteRenderer (vd. cá mập = bóng + vây + đầu cắn + thanh máu + lao găm).
    /// Khi lấy ra từ PrefabPool, mọi SpriteRenderer con được đưa về ĐÚNG trạng thái lúc thiết kế trong prefab
    /// (bật/tắt, màu, lật, thứ tự vẽ, hình) → con cá mập mới không mang dấu vết của con trước.
    /// Lớp con chỉ cần khai báo các ô tham chiếu (kéo thả trong Inspector).
    /// </summary>
    public class SpriteRig : MonoBehaviour, IPoolable
    {
        struct Snapshot
        {
            public bool enabled, flipX, flipY;
            public Color color;
            public int order;
            public Sprite sprite;
            public Vector3 localPos, localScale;
            public Quaternion localRot;
        }

        SpriteRenderer[] parts;
        Snapshot[] defaults;

        /// Lần đầu lấy ra = vừa sinh từ prefab, nên chụp lại trạng thái đó làm "mặc định".
        void Capture()
        {
            if (parts != null) return;
            parts = GetComponentsInChildren<SpriteRenderer>(true);
            defaults = new Snapshot[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var r = parts[i]; var t = r.transform;
                defaults[i] = new Snapshot
                {
                    enabled = r.enabled, flipX = r.flipX, flipY = r.flipY, color = r.color, order = r.sortingOrder, sprite = r.sprite,
                    localPos = t.localPosition, localScale = t.localScale, localRot = t.localRotation,
                };
            }
        }

        public virtual void OnSpawn()
        {
            Capture();
            for (int i = 0; i < parts.Length; i++)
            {
                var r = parts[i]; var d = defaults[i]; var t = r.transform;
                r.enabled = d.enabled; r.flipX = d.flipX; r.flipY = d.flipY; r.color = d.color; r.sortingOrder = d.order; r.sprite = d.sprite;
                if (t != transform) { t.localPosition = d.localPos; t.localScale = d.localScale; t.localRotation = d.localRot; }
            }
        }

        public virtual void OnDespawn()
        {
            Capture();
            foreach (var r in parts) r.enabled = false;
        }
    }
}
