using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("Vật camera bám theo – BeachGame tự gán nhân vật khi vào game.")]
        public Transform target;
        [Tooltip("Độ bám: lớn = camera đuổi theo nhanh, nhỏ = trôi mềm hơn.")]
        public float smooth = 6f;
        [Header("Khung hình (px game)")]
        [Tooltip("Đang lái thuyền: tâm màn hình đặt trước mũi thuyền (về phía biển) thêm chừng này px.")]
        [SerializeField] float sailLookAhead = 28f;
        [Tooltip("Đang lái: dưới đuôi thuyền luôn chừa ít nhất chừng này px mặt biển (tàu to không bị đẩy tụt khỏi màn hình).")]
        [SerializeField] float sternSea = 26f;
        [Tooltip("Trên bờ: tâm màn hình đặt phía trên nhân vật chừng này px → nhân vật ở nửa dưới, phía trước rộng hơn.")]
        [SerializeField] float landLookAhead = 44f;
        Camera cam;
        Vector3 pos;
        static float shake;

        /// Rung camera, amount 0..1.
        public static void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        /// Đặt camera ngay về vị trí mục tiêu (dùng khi dịch chuyển nhân vật đi xa).
        public void Teleport() => SnapToTarget();

        void Awake()
        {
            cam = GetComponent<Camera>();
            pos = transform.position;
        }

        Vector2 pixOff;          // độ lệch camera so với neo (px nguyên, có trễ) – xem LateUpdate
        bool havePix;
        /// Trên bờ, camera đã đuổi kịp chỗ nhìn: khoá chặt vào nhân vật (nhân vật đứng yên tuyệt đối trên màn hình, chỉ cảnh cuộn).
        bool landLocked;

        public void SnapToTarget()
        {
            havePix = false;
            landLocked = false;
            if (target == null) return;
            pos = Clamp(target.position);
            transform.position = new Vector3(BeachLayout.Snap(pos.x), BeachLayout.Snap(pos.y), -10);
        }

        Vector3 Clamp(Vector3 p)
        {
            // biên thế giới (đơn vị Unity): vùng hiển thị rộng hơn vùng đi lại nên thường không bị kẹp
            float ppu = BeachLayout.PPU;
            float halfH = cam.orthographicSize, halfW = BeachLayout.RefW / 2f / ppu;
            float x0 = BeachLayout.WorldX0 / ppu, x1 = (BeachLayout.WorldX0 + BeachLayout.WorldW) / ppu;
            float yTop = (BeachLayout.MapH - BeachLayout.WorldY0) / ppu;                         // y Unity của mép trên
            float yBot = (BeachLayout.MapH - BeachLayout.WorldY0 - BeachLayout.WorldH) / ppu;    // y Unity của mép dưới
            p.x = x1 - x0 > halfW * 2 ? Mathf.Clamp(p.x, x0 + halfW, x1 - halfW) : (x0 + x1) / 2f;
            p.y = yTop - yBot > halfH * 2 ? Mathf.Clamp(p.y, yBot + halfH, yTop - halfH) : (yTop + yBot) / 2f;
            return p;
        }

        PixelPerfectCamera ppc;

        void Update()
        {
            // xoay máy / đổi cỡ cửa sổ: tính lại vùng nhìn (bề ngang co giãn, phóng nguyên)
            if (BeachLayout.FitView(Screen.width, Screen.height) || ppc == null)
            {
                if (ppc == null) ppc = GetComponent<PixelPerfectCamera>();
                if (ppc != null) { ppc.refResolutionX = BeachLayout.RefW; ppc.refResolutionY = BeachLayout.ViewH; }
            }
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 goal, anchor;
            var boat = Boat.Instance;
            if (boat != null && boat.Sailing)
            {
                // đang lái: đẩy thuyền xuống nửa dưới màn hình – mũi thuyền ở khoảng giữa, nửa trên là biển phía trước
                // (dễ chạm / giữ ngón tay phía trên để thuyền tiến tới)
                // tàu dài (tàu cá, tàu phá băng): không đẩy xuống quá – dưới đuôi luôn còn sternSea px mặt biển
                float halfH = cam.orthographicSize * BeachLayout.PPU;
                float below = (boat.HullCenter.y - boat.Pos.y) + boat.HullHalfLen + 4f;    // từ tâm hình tới đáy đuôi (mũi hướng lên)
                float lead = Mathf.Clamp(Mathf.Min(boat.HullHalfLen + sailLookAhead, halfH - below - sternSea), 0f, 999f);
                Vector2 look = boat.Pos - new Vector2(0f, lead);
                goal = Clamp(BeachLayout.ToWorld(look));
                anchor = BeachLayout.ToWorld(boat.Pos);                  // đã khớp pixel như hình thuyền
                landLocked = false;
            }
            else
            {
                goal = Clamp(target.position + new Vector3(0, landLookAhead / BeachLayout.PPU, 0));   // trên bờ: nhân vật ở nửa dưới màn hình
                anchor = target.position;                                // vị trí hình nhân vật (đã khớp pixel)
            }
            if (landLocked) pos = goal;                                  // khoá: camera đi cùng nhân vật, không trễ → không rung tương đối
            else
            {
                pos = Vector3.Lerp(pos, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
                // vừa lên bờ / dịch chuyển: trượt êm tới chỗ nhìn, tới sát (< 1 px) thì khoá lại
                if (!(boat != null && boat.Sailing) && (pos - goal).magnitude * BeachLayout.PPU < 1f) { pos = goal; landLocked = true; }
            }

            // CHỐNG RUNG: camera không tự làm tròn riêng mà bám theo "neo" (nhân vật / thuyền) với độ lệch là số px NGUYÊN,
            // có trễ ±0.75 px. Khi đang đi đều, độ lệch đứng yên → nhân vật / thuyền đứng yên trên màn hình, chỉ cảnh cuộn
            // (trước đây camera và nhân vật làm tròn lệch nhịp nhau → nhân vật nhảy qua lại 1 px = rung rung).
            float ppu = BeachLayout.PPU;
            float offX = (pos.x - anchor.x) * ppu, offY = (pos.y - anchor.y) * ppu;
            if (landLocked) { pixOff.x = Mathf.Round(offX); pixOff.y = Mathf.Round(offY); }   // khoá: độ lệch cố định (chỉ đổi khi chạm mép thế giới)
            else
            {
                if (!havePix || Mathf.Abs(offX - pixOff.x) > 0.75f) pixOff.x = Mathf.Round(offX);
                if (!havePix || Mathf.Abs(offY - pixOff.y) > 0.75f) pixOff.y = Mathf.Round(offY);
            }
            havePix = true;
            Vector3 camPos = Clamp(new Vector3(BeachLayout.Snap(anchor.x) + pixOff.x / ppu, BeachLayout.Snap(anchor.y) + pixOff.y / ppu, 0f));

            // rung màn hình (khi cá mập cắn thuyền): lệch vài pixel, giảm dần
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
            Vector2 jitter = shake > 0f ? new Vector2(Mathf.Round(Random.Range(-1f, 1f) * shake * 4f), Mathf.Round(Random.Range(-1f, 1f) * shake * 3f)) / BeachLayout.PPU : Vector2.zero;
            transform.position = new Vector3(BeachLayout.Snap(camPos.x) + jitter.x, BeachLayout.Snap(camPos.y) + jitter.y, -10);
        }
    }
}
