using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    public enum SpotRole { Shop, Upgrade, BoatSeller, Captain, Chest }

    /// Điểm tương tác đặt trong scene (NPC, rương đồ…): vị trí = chân vật. Các vùng tính bằng px bản đồ so với chân
    /// (trục y hướng XUỐNG). Scene view: vàng = vùng đứng để nói chuyện, xanh dương = vùng chạm để tự đi tới,
    /// tím = chỗ ưa thích để đứng khi tự đi tới.
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        public SpotRole role;
        [Tooltip("Vùng đứng để hiện icon / mở bảng (px, so với chân; y dương = phía dưới).")]
        public Rect talkZone = new Rect(-16, 6, 32, 20);
        [Tooltip("Chạm vào hình: nửa bề ngang (x) và chiều cao (y) khung chạm tính từ chân lên.")]
        public Vector2 tapSize = new Vector2(9, 30);
        [Tooltip("Chỗ ưa thích để đứng khi người chơi chạm NPC (so với chân).")]
        public Vector2 standOffset = new Vector2(0, 12);
        [Tooltip("Mũi tên nhiệm vụ nằm cao bao nhiêu px trên chân.")]
        public float arrowLift = 30f;

        static readonly System.Collections.Generic.Dictionary<SpotRole, Interactable> all = new System.Collections.Generic.Dictionary<SpotRole, Interactable>();

        public Vector2 Foot => BeachLayout.ToMap(transform.position);
        public Rect Zone => new Rect(Foot + talkZone.position, talkZone.size);
        public Rect TapRect => new Rect(Foot.x - tapSize.x, Foot.y - tapSize.y, tapSize.x * 2f, tapSize.y + 4f);
        public Vector2 StandPoint => Foot + standOffset;

        public static Interactable Get(SpotRole r) => all.TryGetValue(r, out var i) && i != null ? i : null;
        public static Vector2 FootOr(SpotRole r, Vector2 fallback) { var i = Get(r); return i != null ? i.Foot : fallback; }
        public static Rect ZoneOr(SpotRole r, Rect fallback) { var i = Get(r); return i != null ? i.Zone : fallback; }

        void OnEnable() { if (Application.isPlaying) all[role] = this; }
        void OnDisable() { if (Application.isPlaying && Get(role) == this) all.Remove(role); }

        void OnDrawGizmosSelected() => DrawZones();
        void OnDrawGizmos() { if (role != SpotRole.Chest) DrawZones(); }

        void DrawZones()
        {
            float k = 1f / BeachLayout.PPU;
            Vector3 W(Vector2 m) => new Vector3(m.x * k, (BeachLayout.MapH - m.y) * k, 0f);
            void R(Rect r, Color c) { Gizmos.color = c; Gizmos.DrawWireCube(W(r.center), new Vector3(r.width * k, r.height * k, 0f)); }
            if (role != SpotRole.Chest) R(Zone, new Color(1f, 0.85f, 0.2f, 0.9f));
            R(TapRect, new Color(0.3f, 0.7f, 1f, 0.6f));
            Gizmos.color = new Color(1f, 0.3f, 1f, 0.9f);
            Gizmos.DrawWireSphere(W(StandPoint), 1.5f * k);
        }
    }
}
