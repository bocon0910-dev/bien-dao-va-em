using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Beach.Fishing;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Thủy cung ngoài đảo (mỗi đảo một cái, rừng dừa bên trái lều; Đảo Băng: ngay dưới hồ băng).
    ///  - Chưa xây: khu đất ngổn ngang vật liệu. Chạm vào → đi tới → hỏi "Xây thủy cung?" (50k / Đảo Băng 150k) → xây xong ngay.
    ///  - Đã xây: toà thủy cung có đèn sáng. Chạm vào → đi tới cửa → vào bên trong (AquariumUI).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public class AquariumSite : MonoBehaviour
    {
        /// Giữa mép dưới khu đất / toà nhà (cửa vào ở ngay trên điểm này).
        public static Vector2 Base => Islands.IsIce ? new Vector2(-160, 474) : new Vector2(-150, 372);
        /// Chỗ nhân vật đứng trước cửa / trước khu đất.
        public static Vector2 StandPoint => Base + new Vector2(0, 9);
        /// Đứng trong vùng này là "ở gần" (bấm E / chạm để vào).
        public static Rect TalkZone => new Rect(Base.x - 18, Base.y - 2, 36, 20);
        /// Chạm vào vùng này (cả toà nhà / khu đất) → đi tới StandPoint rồi tự mở.
        public static Rect TapRect => new Rect(Base.x - AquariumArt.BuildW / 2f, Base.y - AquariumArt.BuildH, AquariumArt.BuildW, AquariumArt.BuildH + 4);

        /// Cây cối / đá rải ngẫu nhiên không được mọc vào chỗ này.
        public static bool Blocks(Vector2 p) =>
            p.x > Base.x - 64 && p.x < Base.x + 64 && p.y > Base.y - 112 && p.y < Base.y + 24;

        public static bool Near { get; private set; }
        public static bool Built => Progress.AquariumBuilt(Progress.CurrentIsland);

        PlayerController player;
        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Hình thủy cung: phòng, bể, nền đất xây, các cấp nâng cấp.")]
        [SerializeField] AquariumArtAsset aquariumArt;
        public AquariumArtAsset ArtAsset => aquariumArt;

        [Header("Hình trong scene (BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung đặt sẵn; thiếu thì tự tạo)")]
        public SpriteRenderer plotSr;
        public SpriteRenderer buildSr, glowSr;
        [Tooltip("Hạt bụi bay lúc vừa xây xong (10 hạt).")] public SpriteRenderer[] dust;
        [Tooltip("Đèn ấm trước cửa (đặt sẵn ở World/Aquarium/AquariumLight; trống thì tự tạo). Code chỉ bật/tắt cường độ.")] public Light2D doorLight;
        public const float DoorLightIntensity = 0.75f;
        public static readonly Color DoorLightColor = new Color(0.55f, 0.85f, 1f);
        public static readonly Vector2 DoorLightOffset = new Vector2(0, -20);
        bool colliderAdded;
        float popT = 99f;
        Vector2[] dustV;

        // huy hiệu trên đầu nhân vật khi đứng trước cửa (như NPC): búa = xây · bể cá = vào – chạm vào để dùng (người chơi joystick)
        Camera cam;
        SpriteRenderer badge;
        Sprite buildA, buildB, enterA, enterB;
        Material badgeUnlit;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p;
            cam = camera;
            Near = false;
            badgeUnlit = unlit;      // huy hiệu vẽ code chỉ dựng lười khi HeadBadge chưa có icon
            Vector3 at = BeachLayout.ToWorld(Base);
            int order = BeachLayout.Order(Base.y);

            // hình đã xuất ra PNG (Đảo Băng có bản phủ tuyết riêng); chưa xuất thì vẽ bằng code như cũ
            bool frost = Islands.IsIce;
            var art = AquariumArtAsset.Instance;
            Sprite plotS = art != null ? (frost ? art.plotIce : art.plotBeach) : null;
            Sprite buildS = art != null ? (frost ? art.buildingIce : art.buildingBeach) : null;
            Sprite glowS = art != null ? art.buildingGlow : null;
            if (plotS == null || buildS == null)
            {
                // Đảo Băng: phủ tuyết lên khu đất + toà nhà như mọi vật khác trên đảo
                if (frost) { BeachArt.FrostCover = 0.45f; BeachArt.FrostSeed = 17; PixelCanvas_SetFilter(true); }
                plotS = AquariumArt.Plot().ToSprite(AquariumArt.PlotW / 2, AquariumArt.PlotH);
                buildS = AquariumArt.Building().ToSprite(AquariumArt.BuildW / 2, AquariumArt.BuildH);
                if (frost) PixelCanvas_SetFilter(false);
            }
            if (glowS == null) glowS = AquariumArt.BuildingGlow().ToSpriteOwn(AquariumArt.BuildW / 2, AquariumArt.BuildH);
            plotSr = Use(plotSr, "AquariumPlot", lit, order);
            buildSr = Use(buildSr, "Aquarium", lit, order);
            glowSr = Use(glowSr, "AquariumGlow", unlit, order + 1);
            plotSr.sprite = plotS;
            buildSr.sprite = buildS;
            glowSr.sprite = glowS;
            plotSr.transform.position = buildSr.transform.position = glowSr.transform.position = at;

            // đèn ấm trước cửa (chỉ bật khi đã xây)
            if (doorLight == null)
            {
                var lg = new GameObject("AquariumLight");
                lg.transform.SetParent(transform, false);
                lg.transform.position = BeachLayout.ToWorld(Base + DoorLightOffset);
                doorLight = lg.AddComponent<Light2D>();
                doorLight.lightType = Light2D.LightType.Sprite;
                doorLight.lightCookieSprite = art != null && art.doorLightCookie != null ? art.doorLightCookie : BeachArt.LightCookie(40);
                doorLight.color = DoorLightColor;
            }
            doorLight.intensity = 0f;

            // bụi bay lúc vừa xây xong
            const int DustCount = 10;
            var dustS = art != null ? art.dust : null;
            if (dustS == null)
            {
                var dc = new Beach.Pixel.PixelCanvas(3, 3);
                dc.Rect(0, 1, 3, 1, Beach.Pixel.Pal.C(222, 206, 170)); dc.Rect(1, 0, 1, 3, Beach.Pixel.Pal.C(222, 206, 170));
                dustS = dc.ToSprite(1, 1);
            }
            if (dust == null || dust.Length < DustCount) System.Array.Resize(ref dust, DustCount);
            dustV = new Vector2[dust.Length];
            for (int i = 0; i < dust.Length; i++) { dust[i] = Use(dust[i], "Dust", unlit, order + 2); dust[i].sprite = dustS; }

            Refresh();
        }

        /// Dùng hình đặt sẵn trong scene (đổi vật liệu + thứ tự vẽ); không có thì tạo mới.
        SpriteRenderer Use(SpriteRenderer scene, string n, Material m, int order)
        {
            if (scene == null) return UiKit.NewSr(n, transform, m, order);
            scene.sharedMaterial = m;
            scene.sortingOrder = order;
            scene.enabled = false;
            return scene;
        }

        static void PixelCanvas_SetFilter(bool on) => Beach.Pixel.PixelCanvas.Filter = on ? BeachArt.FrostFilter : (System.Action<Beach.Pixel.PixelCanvas>)null;

        /// Hiện khu đất hay toà nhà theo trạng thái đã xây; thêm vùng chặn đi lại tương ứng.
        void Refresh()
        {
            bool built = Built;
            plotSr.enabled = !built;
            buildSr.enabled = glowSr.enabled = built;
            doorLight.intensity = built ? DoorLightIntensity : 0f;
            if (!colliderAdded)
            {
                AddBodyCollider(built);
                colliderAdded = true;
            }
        }

        /// Phần "thân" chặn đi lại – phủ kín mặt đất của khu đất / toà nhà (không lách được vào góc rồi chui xuống dưới hình),
        /// chừa lối đứng trước cửa (StandPoint).
        public static Rect Body(bool built) => built
            ? Rect.MinMaxRect(Base.x - 47, Base.y - 56, Base.x + 47, Base.y - 3)
            : Rect.MinMaxRect(Base.x - 47, Base.y - 62, Base.x + 47, Base.y - 2);

        public static void AddBodyCollider(bool built)
        {
            var r = Body(built);
            BeachLayout.AddBox(r.xMin, r.yMin, r.xMax, r.yMax);
        }

        /// Đứng đủ gần để dùng: bãi đất – sát BẤT KỲ cạnh nào (nút xây); toà nhà – trước cửa (vào trong).
        public static bool InReach(Vector2 p, bool built)
        {
            if (built) return TalkZone.Contains(p);
            var r = Body(false);
            return p.x > r.xMin - 14 && p.x < r.xMax + 14 && p.y > r.yMin - 14 && p.y < r.yMax + 18;
        }

        void Update()
        {
            if (player == null) return;
            var kb = Keyboard.current;
            bool action = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || UiKit.AutoAction;
            bool blocked = FishingController.Busy || InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen
                           || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AquariumUI.Inside
                           || (Boat.Instance != null && Boat.Instance.InBoat);
            Vector2 p = player.MapPos;
            Near = !blocked && InReach(p, Built);
            // chạm huy hiệu trên đầu (như NPC) – người chơi joystick không có "chạm để tự đi tới"
            bool tapBadge = false;
            if (Near && FishingController.PointerPressed(out Vector2 scr) && cam != null)
            {
                Vector2 sp = UiKit.ScreenPx(cam, scr);
                Vector2 c = UiKit.MapToScreenPx(cam, p) + new Vector2(0, -36);
                tapBadge = Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
            }
            if (Near && (action || tapBadge) && !UiKit.Consumed)
            {
                UiKit.Consume();
                if (Built) AquariumUI.Enter();
                else AskBuild();
            }
            UpdateBadge(p);
            UpdateDust();
        }

        void UpdateBadge(Vector2 p)
        {
            bool want = Near && !AquariumUI.Inside && !ConfirmDialog.IsOpen;
            if (want && Beach.UI.HeadBadge.Show(Built ? "aquarium_enter" : "aquarium_build")) want = false;
            if (want && badge == null)       // lười: chỉ vẽ icon cũ khi HeadBadge chưa có
            {
                buildA = AquariumArt.Badge(false, false).ToSprite(AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
                buildB = AquariumArt.Badge(false, true).ToSprite(AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
                enterA = AquariumArt.Badge(true, false).ToSprite(AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
                enterB = AquariumArt.Badge(true, true).ToSprite(AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
                badge = UiKit.NewSr("AquariumBadge", transform, badgeUnlit, 2500);
            }
            if (badge != null) badge.enabled = want;
            if (!want) return;
            float time = Time.time;
            bool glow = Mathf.FloorToInt(time * 2f) % 2 == 1;
            badge.sprite = Built ? (glow ? enterB : enterA) : (glow ? buildB : buildA);
            int bob = Mathf.FloorToInt(time * 2.5f) % 2;
            badge.transform.position = BeachLayout.ToWorld(p + new Vector2(0, -25 - bob));
        }

        void AskBuild()
        {
            var id = Progress.CurrentIsland;
            int price = Progress.AquariumPrice(id);
            bool can = Progress.Money >= price;
            ConfirmDialog.Instance.Ask("Xây thủy cung?", can ? Beach.UI.InventoryArt.Money(price) + " xu" : "Cần " + Beach.UI.InventoryArt.Money(price) + " xu – chưa đủ!",
                                       "Xây", can, () =>
                                       {
                                           if (!Progress.TryBuildAquarium(id)) return;
                                           colliderAdded = false;
                                           Refresh();
                                           popT = 0f;
                                           for (int i = 0; i < dust.Length; i++)
                                           {
                                               float a = i / (float)dust.Length * Mathf.PI * 2f;
                                               dustV[i] = new Vector2(Mathf.Cos(a) * 40f, Mathf.Sin(a) * 18f - 8f);
                                           }
                                       });
        }

        void UpdateDust()
        {
            popT += Time.deltaTime;
            bool on = popT < 0.8f;
            for (int i = 0; i < dust.Length; i++)
            {
                dust[i].enabled = on;
                if (!on) continue;
                Vector2 p = Base + new Vector2(0, -6) + dustV[i] * popT;
                dust[i].transform.position = BeachLayout.ToWorld(p);
                dust[i].color = new Color(1, 1, 1, Mathf.Ceil((1f - popT / 0.8f) * 4f) / 4f);
            }
            // toà nhà "bật" lên lúc vừa xây
            float s = popT < 0.25f ? 1f + 0.08f * Mathf.Sin(popT / 0.25f * Mathf.PI) : 1f;
            buildSr.transform.localScale = glowSr.transform.localScale = new Vector3(s, s, 1);
        }
    }
}
