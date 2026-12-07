using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;
using Beach.UI;
using Beach.Fishing;

namespace Beach
{
    /// <summary>
    /// Đảo hải đăng ở cuối Vực thẳm, thẳng ra từ Đảo Dừa (chỉ tàu cá lớn tới được).
    ///  - Thuyền vào sát bến gỗ phía nam → nút "Lên đảo": thuyền đậu bên bến, người bước lên đi dạo được trên đảo.
    ///  - Lão Khải ngồi cạnh lửa trại: chạm / E để nói chuyện (truyền thuyết Long Ngư Vực Thẳm).
    ///  - Hải đăng chưa vào được (cửa xích khoá, đèn đã tắt).
    ///  - Ra đầu bến → nút "Lên thuyền".
    ///  - Đang ở Vực thẳm mà tháp ngoài màn hình: biểu tượng hải đăng ở mép màn hình chỉ hướng.
    /// </summary>
    public class Lighthouse : MonoBehaviour
    {
        public static Lighthouse Instance { get; private set; }
        /// Đảo hải đăng đang dựng trong cảnh (cờ thường, rẻ hơn so sánh Unity Object mỗi lần dò chỗ đứng).
        public static bool Active;

        /// TEST: đưa thuyền đang lái tới ngay phía nam đảo hải đăng (trước đầu bến). Trả về false nếu không đang lái thuyền.
        public static bool DevTeleportBoat()
        {
            var boat = Boat.Instance;
            if (Instance == null || boat == null || !boat.Sailing) return false;
            Vector2 p = boat.IsleMoorPoint + new Vector2(0f, boat.HalfLength + 70f);
            if (!boat.TeleportTo(p, -Mathf.PI / 2f)) return false;
            WaterSurface.Splash(p, 0.8f, 8);
            return true;
        }

        /// Tâm đảo trên bản đồ (≈ 9.520 px ra khơi từ bến – trong tầm Vực thẳm 9.750 px).
        /// Số cố định theo chỗ đặt đảo hải đăng trong scene (Offshore/LighthouseIsle) – không đi theo SeaArea.
        public static readonly Vector2 Center = new Vector2(128, 102 - 9520);
        static Vector2 Img(float x, float y) => new Vector2(Center.x - BeachArt.IsleCX + x, Center.y - BeachArt.IsleCY + y);

        public static Vector2 TowerFoot => Center + new Vector2(30, -22);
        public static Vector2 KhaiFoot => Center + new Vector2(-62, 4);
        public static Vector2 FirePos => Center + new Vector2(-40, 6);
        /// Bến đảo cho Boat (y hệt bến nhà): mép trái cầu tàu, hàng cầu ván, mép nam đảo (mũi thuyền neo không vượt quá).
        public static float PierSideX => PierX0;
        public static float PlankY => Center.y + 118f;
        public static float IsleSouthY => Center.y + BeachArt.IsleRY * 1.1f + 6f;
        public static readonly Rect TalkZone = new Rect(Center.x - 60, Center.y - 6, 28, 24);
        static float PierX0 => Center.x - 9;
        static float PierX1 => Center.x + 9;
        static float PierY0 => Center.y + 50;
        static float PierY1 => Center.y - BeachArt.IsleCY + BeachArt.IsleH - 2;

        /// Đang ở khu đảo hải đăng (để vùng đi bộ / tìm đường dùng vùng của đảo này).
        public static bool InArea(float x, float y) => Mathf.Abs(x - Center.x) < 190f && Mathf.Abs(y - Center.y) < 150f;

        public static bool OnPier(float x, float y) => x >= PierX0 && x <= PierX1 && y >= PierY0 && y <= PierY1;

        /// Đi bộ được trên đảo hải đăng (cát / cỏ / bến), trừ chân tháp, người, lửa, đá.
        public static bool Walkable(float x, float y)
        {
            if (OnPier(x, y)) return true;
            // bậc thang từ đầu cầu tàu lên mặt đảo: chồng 14 px vào mép đảo để hai vùng liền nhau (không có khe giữa cầu và đảo),
            // chân thang loe rộng cho dễ rẽ trái / phải
            float ry = y - Center.y;
            if (ry >= 36f && ry < 60f)
            {
                float hw = 9f + Mathf.Clamp01((60f - ry) / 14f) * 7f;
                if (Mathf.Abs(x - Center.x) <= hw) return true;
            }
            float dx = (x - Center.x) / BeachArt.IsleRX, dy = (y - Center.y) / BeachArt.IsleRY;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > BeachArt.IsleEdge(Mathf.Atan2(dy, dx)) * (BeachArt.IslePlateau - 0.03f)) return false;   // chỉ mặt đỉnh đảo (vách đá không đi được)
            float tx = (x - (Center.x + 30)) / 25f, ty = (y - (Center.y - 28)) / 12f;
            if (tx * tx + ty * ty < 1f) return false;                                    // chân tháp
            if (Near(x, y, KhaiFoot, 6f) || Near(x, y, FirePos, 7f)) return false;
            foreach (var b in Boulders) if (Near(x, y, b, b.z)) return false;
            return true;
        }

        static bool Near(float x, float y, Vector2 c, float r) { float dx = x - c.x, dy = (y - c.y) * 1.6f; return dx * dx + dy * dy < r * r; }
        static bool Near(float x, float y, Vector3 c, float r) => Near(x, y, new Vector2(c.x, c.y), r);

        // đá ven đảo (khớp BeachArt.IsleGround): x, y, bán kính va chạm
        static readonly Vector3[] Boulders = { };      // đã bỏ đá ven đảo cho thuyền dễ cập

        static readonly string[] KhaiText =
        {
            "Ồ… có người tới được tận đây cơ à? Hiếm lắm đấy.",
            "Tôi là Khải. Ba mươi năm nay tôi lần theo một truyền thuyết của dân chài vùng này.",
            "Họ gọi nó là Long Ngư Vực Thẳm – loài thằn lằn biển lẽ ra đã tuyệt chủng từ thời khủng long.",
            "Cậu thấy bộ xương khổng lồ ngoài khơi rồi chứ? Đó chỉ là một con đã chết. Tôi tin vẫn còn một con sống dưới Vực thẳm.",
            "Ngày xưa, mỗi lần ngọn hải đăng này sáng đèn, nó lại trồi lên. Nhưng đèn tắt đã lâu, cửa tháp cũng bị khoá chặt…",
            "Nếu cậu tìm được cách thắp lại ngọn đèn, hãy quay lại tìm tôi.",
        };

        // ---- vật thấy được: đặt sẵn trong scene bằng menu BienDao/Dựng lại (đã chạy)/Đảo hải đăng vào scene (con của object Lighthouse) ----
        // LƯU Ý: Center / TowerFoot / KhaiFoot / FirePos / TalkZone / bến / Walkable vẫn nằm trong code (gameplay) –
        // kéo object trong scene chỉ dời HÌNH, không dời chỗ va chạm / vùng nói chuyện.
        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Hình đảo hải đăng: nền đảo, tháp, Lão Khải, lửa trại…")]
        [SerializeField] OffshoreArtAsset isleArt;
        public OffshoreArtAsset IsleArt => isleArt;

        [Header("Vật trong scene (để trống = code tự dựng tạm)")]
        [Tooltip("Nền đảo + bến.")] [SerializeField] SpriteRenderer groundSr;
        [Tooltip("Tháp hải đăng.")] [SerializeField] SpriteRenderer towerSr;
        [Tooltip("Lão Khải (code đổi khung nói / ngồi).")] [SerializeField] SpriteRenderer khaiSr;
        [Tooltip("Lửa trại trên đảo (FrameLoop tự chạy hoạt ảnh).")] [SerializeField] SpriteRenderer fireSr;
        [Tooltip("Ánh lửa (SineFlicker tự chập chờn).")] [SerializeField] Light2D fireLight;
        [Tooltip("Biểu tượng hải đăng chỉ hướng – con của Main Camera.")] [SerializeField] SpriteRenderer farIcon;
        [Header("Khung hình")]
        [Tooltip("Lão Khải: 3 khung (0 = ngồi, 1 = chớp mắt, 2 = đang nói).")] [SerializeField] Sprite[] khaiFrames;
        [Tooltip("Biểu tượng chỉ hướng: các khung viền nhấp nháy.")] [SerializeField] Sprite[] farFrames;

        PlayerController player;
        Camera cam;
        Material unlitMat;
        SpriteRenderer badge;       // chỉ dùng khi Player chưa có HeadBadge kiểu "talk" (đường cũ)
        Sprite badgeTalk;

        public static bool NearTalk { get; private set; }

        // vị trí / lớp vẽ chuẩn của từng vật (builder trong Editor dùng lại để đặt đúng chỗ)
        public static Vector3 GroundWorld => BeachLayout.ToWorld(Img(0, 0));
        public static Vector3 TowerWorld => BeachLayout.ToWorld(TowerFoot);
        public static Vector3 KhaiWorld => BeachLayout.ToWorld(KhaiFoot);
        public static Vector3 FireWorld => BeachLayout.ToWorld(FirePos);
        public static Vector3 FireLightWorld => BeachLayout.ToWorld(FirePos + new Vector2(0, -4));
        public static int TowerOrder => BeachLayout.Order(TowerFoot.y);
        public static int KhaiOrder => BeachLayout.Order(KhaiFoot.y);
        public static int FireOrder => BeachLayout.Order(FirePos.y);
        public const int FarIconOrder = 3140;
        public static readonly Color FireLightColor = new Color(1f, 0.62f, 0.3f);
        public const float FireLightIntensity = 0.9f;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            Instance = this; Active = true;
            player = p; cam = camera; unlitMat = unlit;
            FallbackBuild(lit, unlit);

            // thuyền không lao lên đảo / bến: các dải chữ nhật phủ đảo (như tàu phá băng ở bến)
            // quét từng hàng 4 px theo đúng mép đảo đã vẽ (IsleEdge méo tới ±16%) + 3 px bãi cát ướt
            for (float y = -BeachArt.IsleRY * 1.25f; y < BeachArt.IsleRY * 1.25f; y += 4f)
            {
                float x0 = float.MaxValue, x1 = float.MinValue;
                for (float x = -BeachArt.IsleRX * 1.25f; x <= BeachArt.IsleRX * 1.25f; x += 1f)
                    for (float yy = y; yy < y + 4f; yy += 1f)
                    {
                        float dx = x / BeachArt.IsleRX, dy = yy / BeachArt.IsleRY;
                        if (Mathf.Sqrt(dx * dx + dy * dy) / BeachArt.IsleEdge(Mathf.Atan2(dy, dx)) > 1.03f) continue;
                        x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); break;
                    }
                if (x0 > x1) continue;
                BeachLayout.ExtraObstacles.Add(new Rect(Center.x + x0, Center.y + y, x1 - x0 + 1f, 4f));
            }
            BeachLayout.ExtraObstacles.Add(new Rect(PierX0 - 3f, PierY0, PierX1 - PierX0 + 6f, PierY1 - PierY0 + 4f));
        }

        /// Giàn giáo tạm: chỉ dựng vật nào CHƯA được gán trong scene (như trước khi chạy menu). Vẽ y hệt bản scene.
        void FallbackBuild(Material lit, Material unlit)
        {
            var art = OffshoreArtAsset.Isle;
            if (groundSr == null)
            {
                groundSr = UiKit.NewSr("IsleGround", transform, lit, BeachLayout.OrderSeaRock);
                groundSr.sprite = art != null ? art.isleGround : BeachArt.IsleGround().ToSprite(0f, 0f);
                groundSr.transform.position = GroundWorld;
                groundSr.enabled = true;
            }
            if (towerSr == null)
            {
                towerSr = UiKit.NewSr("Lighthouse", transform, lit, TowerOrder);
                towerSr.sprite = art != null ? art.tower : BeachArt.Tower().ToSprite(BeachArt.TowerW / 2f, BeachArt.TowerH);
                towerSr.transform.position = TowerWorld;
                towerSr.enabled = true;
            }
            if (khaiFrames == null || khaiFrames.Length < 3)
                khaiFrames = art != null ? art.khai : new[] { BeachArt.Khai(0).ToSprite(BeachArt.KhaiW / 2f, BeachArt.KhaiH), BeachArt.Khai(1).ToSprite(BeachArt.KhaiW / 2f, BeachArt.KhaiH),
                                     BeachArt.Khai(2).ToSprite(BeachArt.KhaiW / 2f, BeachArt.KhaiH) };
            if (khaiSr == null)
            {
                khaiSr = UiKit.NewSr("LaoKhai", transform, lit, KhaiOrder);
                khaiSr.sprite = khaiFrames[0];
                khaiSr.transform.position = KhaiWorld;
                khaiSr.enabled = true;
            }
            if (fireSr == null)
            {
                var fireFrames = art != null ? art.campfire : new[] { BeachArt.Campfire(0).ToSprite(6f, 14f), BeachArt.Campfire(1).ToSprite(6f, 14f), BeachArt.Campfire(2).ToSprite(6f, 14f) };
                fireSr = UiKit.NewSr("IsleFire", transform, unlit, FireOrder);
                fireSr.transform.position = FireWorld;
                fireSr.enabled = true;
                var loop = fireSr.gameObject.AddComponent<FrameLoop>();
                loop.frames = fireFrames; loop.fps = 8f; loop.pingPong = false;
            }
            if (fireLight == null)
            {
                var lgo = new GameObject("IsleFireLight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.position = FireLightWorld;
                fireLight = lgo.AddComponent<Light2D>();
                fireLight.lightType = Light2D.LightType.Sprite;
                fireLight.lightCookieSprite = art != null ? art.fireCookie : BeachArt.LightCookie(28);
                fireLight.color = FireLightColor;
                fireLight.intensity = FireLightIntensity;
                lgo.AddComponent<SineFlicker>();
            }
            if (farFrames == null || farFrames.Length == 0)
            {
                if (art != null) farFrames = art.lighthouseIcon;
                else
                {
                    farFrames = new Sprite[BeachArt.LighthouseIconFrames];
                    for (int i = 0; i < farFrames.Length; i++)
                        farFrames[i] = BeachArt.LighthouseIcon(i).ToSprite(BeachArt.LighthouseIconW / 2f, BeachArt.LighthouseIconH / 2f);
                }
            }
            if (farIcon == null)
            {
                farIcon = UiKit.NewSr("LighthouseFar", cam.transform, unlit, FarIconOrder);
                farIcon.sprite = farFrames[0];
            }
        }

        /// Hình nút nói chuyện (khung nút + dấu ✓). BadgeBuilder (Editor) nướng ra PNG cho HeadBadge "talk";
        /// runtime chỉ vẽ lại khi Player chưa có kiểu "talk" (đường cũ).
        public static PixelCanvas TalkBadgeCanvas()
        {
            var c = new PixelCanvas(21, 22);
            InventoryArt.ButtonFrame(c, 2, 1, 17, 17);
            c.Rect(9, 18, 3, 1, Pal.C(36, 50, 90)); c.Set(10, 19, Pal.C(36, 50, 90));
            var ic = QuestArt.Icon(QuestIcon.Check);
            for (int y = 0; y < ic.H; y++) for (int x = 0; x < ic.W; x++) { var p = ic.Get(x, y); if (p.a > 0) c.Set(5 + x, 4 + y, p); }
            c.Outline(Pal.C(14, 12, 26));
            return c;
        }
        public static Sprite TalkBadgeSprite() => TalkBadgeCanvas().ToSprite(10.5f, 21f);

        void OnDestroy() { if (Instance == this) { Instance = null; Active = false; } }

        void Update()
        {
            if (player == null) return;
            float t = Time.time;
            khaiSr.sprite = QuestUI.TalkingWith == "Lão Khải" ? khaiFrames[Mathf.FloorToInt(t * 6f) % 2 == 0 ? 2 : 0] : khaiFrames[Mathf.FloorToInt(t * 1.4f) % 2];

            var boat = Boat.Instance;
            var kb = Keyboard.current;
            bool action = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || UiKit.AutoAction;
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;
            bool busy = FishingController.Busy || QuestUI.DialogOpen || ConfirmDialog.IsOpen || InventoryUI.IsOpen || SettingsUI.IsOpen || AlbumUI.IsOpen;

            Vector2 pp = player.MapPos;
            // ---- nói chuyện ----
            NearTalk = !busy && !player.InBoat && TalkZone.Contains(pp);

            // icon trên đầu người chơi: HeadBadge "talk" (prefab Player); chưa có thì vẽ icon cũ
            bool headBadge = NearTalk && HeadBadge.Show("talk");
            if (badge != null) badge.enabled = false;
            if (NearTalk)
            {
                Vector2 anchor = pp + new Vector2(0, -25);
                if (!headBadge)
                {
                    if (badge == null) { badge = UiKit.NewSr("IsleBadge", transform, unlitMat, 2500); badgeTalk = TalkBadgeSprite(); }
                    int bob = Mathf.FloorToInt(t * 2.5f) % 2;
                    badge.enabled = true;
                    badge.sprite = badgeTalk;
                    badge.transform.position = BeachLayout.ToWorld(anchor + new Vector2(0, -bob));
                }
                Vector2 bc = UiKit.MapToScreenPx(cam, anchor + new Vector2(0, -10));
                bool hit = pointer && Mathf.Abs(sp.x - bc.x) <= 13 && Mathf.Abs(sp.y - bc.y) <= 14;
                if (action || hit)
                {
                    UiKit.Consume();
                    player.Facing = BeachArt.Facing.Left; QuestUI.Talk("Lão Khải", KhaiText, "khai");
                }
            }
            UpdateFarIcon(boat);
        }

        /// Ở Vực thẳm mà tháp ngoài màn hình: biểu tượng hải đăng ở mép màn hình, đúng hướng tới đảo.
        void UpdateFarIcon(Boat boat)
        {
            bool show = boat != null && boat.Sailing && boat.Zone >= 3;
            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float halfW = BeachLayout.RefW / 2f, halfH = UiKit.HalfH(cam);
            Vector2 d = Center - camMap;
            if (show && Mathf.Abs(d.x) < halfW - 10f && Mathf.Abs(d.y) < halfH - 10f) show = false;     // đã thấy trên màn hình
            farIcon.enabled = show;
            if (!show) return;
            farIcon.sprite = farFrames[Mathf.FloorToInt(Time.time * 5f) % farFrames.Length];   // viền nhấp nháy
            float m = 20f;
            float k = Mathf.Min((halfW - m) / Mathf.Max(0.01f, Mathf.Abs(d.x)), (halfH - m - 20f) / Mathf.Max(0.01f, Mathf.Abs(d.y)));
            Vector2 s = d * k;
            float bob = Mathf.Round(Mathf.Sin(Time.time * 3f) * 1f);
            farIcon.transform.localPosition = new Vector3(BeachLayout.Snap(s.x / BeachLayout.PPU), BeachLayout.Snap(-(s.y + bob) / BeachLayout.PPU), 10f);
        }
    }
}
