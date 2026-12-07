using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;
using Beach.UI;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// <summary>
    /// Vòng câu cá:
    ///  Idle (đứng sát mép nước → icon cần câu trên đầu, bấm icon / Space để quăng)
    ///  → Windup → Casting (phao bay) → Waiting "(...)" (bấm di chuyển để thu cần)
    ///  → Bite "(!)" (thanh vòng cung tự hiện trên đầu) → Fight
    ///  → FishFlying → Showing (giơ cá qua đầu + thẻ thông tin).
    ///
    /// Fight – kéo cá bằng thanh vòng cung:
    ///  - Vạch trắng bị cá kéo trôi về trái; mỗi lần chạm màn hình (bất kỳ đâu trừ joystick) hoặc Space, vạch nảy sang phải.
    ///  - Giữ vạch trong vùng xanh ở giữa thì tiến độ kéo tăng; ra ngoài thì tiến độ tụt dần.
    ///  - Thanh thời gian đầy là kéo được cá. Thời gian giữ theo độ hiếm (FightStyle.HoldSeconds 6–10 giây).
    ///    Giữ liền trong vùng xanh: đầy nhanh dần tới ×1,5 (chuỗi).
    ///  - Vạch chạm mép trái (cá sổng) hoặc mép phải (đứt dây) quá 1 giây thì mất cá.
    ///  - Cá càng "khoẻ" so với cấp Sức khỏe của cần: vùng xanh càng hẹp, mỗi cú bấm nảy càng mạnh và thất thường,
    ///    cá kéo càng nhanh và giật càng dữ.
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Dữ liệu các loài cá: vùng sống, độ hiếm, giá, sức kéo… Album, thủy cung, cửa hàng, nhiệm vụ cũng đọc file này.")]
        [SerializeField] Beach.Data.FishDatabase fishDatabase;
        [Tooltip("Dữ liệu cần câu + balo (cửa hàng nâng cấp bán theo file này).")]
        [SerializeField] Beach.Data.RodDatabase rodDatabase;
        [Tooltip("Thông số trận kéo cá. Chỉnh lúc Play vẫn giữ lại.")]
        [SerializeField] FightTuning fightTuning;
        [Tooltip("Hình bộ câu: tư thế người câu, phao, dây, đèn.")]
        [SerializeField] FishingArtAsset fishingArt;
        public Beach.Data.FishDatabase FishDb => fishDatabase;
        public Beach.Data.RodDatabase RodDb => rodDatabase;
        public FightTuning Tuning => fightTuning;
        public FishingArtAsset FishingArt => fishingArt;

        [System.Serializable]
        public class LineStyle
        {
            [Tooltip("Màu dây câu.")] public Color32 lineColor = new Color32(228, 236, 250, 210);
            [Tooltip("Độ võng dây (px) lúc phao đang bay.")] public float sagCasting = 2f;
            [Tooltip("Độ võng dây (px) lúc chờ cá cắn.")] public float sagWaiting = 5f;
            [Tooltip("Cần cong (px) lúc cá vừa cắn.")] public float bendBite = 2.5f;
            [Tooltip("Rung thêm (px) lúc cá cắn / tần số rung.")] public float shakeBite = 1.2f, shakeBiteHz = 34f;
            [Tooltip("Cần cong (px) lúc kéo cá + thêm theo độ khó (0..1).")] public float bendFight = 3f, bendFightHard = 4f;
            [Tooltip("Rung thêm (px) lúc kéo / tần số rung.")] public float shakeFight = 0.6f, shakeFightHz = 40f;
            [Tooltip("Cần cong (px) lúc nhấc cá lên.")] public float bendFlying = 4f;
        }
        [Header("Cần + dây câu (vẽ theo từng khung vì cong / võng theo lực cá; màu cần ở Rod Database)")]
        [SerializeField] LineStyle lineStyle = new LineStyle();

        [Header("Cá mở màn (đảm bảo tiền đầu game)")]
        [Tooltip("Con cá thứ 5 người chơi câu được: loài này, cỡ Starter Epic Cm (kéo file loài cá trong Assets/Data/Fish).")]
        [SerializeField] Beach.Data.FishSpeciesAsset starterEpic;
        [SerializeField] int starterEpicCm = 110;
        [Tooltip("Con cá thứ 6: loài này, cỡ Starter Legend Cm.")]
        [SerializeField] Beach.Data.FishSpeciesAsset starterLegend;
        [SerializeField] int starterLegendCm = 36;

        [Header("Bộ hình câu cá")]
        [Tooltip("Object World/FishingRig (menu BienDao/Đưa vào scene/Bộ câu cá). Để trống hoặc thiếu ô thì code tự dựng cả bộ như cũ.")]
        [SerializeField] FishingRig rig;
        [Tooltip("Material thanh kéo cá (Assets/Art/FightArc/FightArc.mat): mọi màu, bán kính, độ dày nằm trên Material này – chỉnh lúc Play thấy ngay.")]
        [SerializeField] Material fightArcMaterial;
        [Tooltip("Khung thanh kéo (Assets/Art/FightArc/FightArcFrame.png): cỡ PNG = lưới pixel của thanh, vẽ 2 con cá nhỏ ở hai đầu.")]
        [SerializeField] Sprite fightArcFrame;


        enum State { Idle, Windup, Casting, Waiting, Bite, Fight, FishFlying, Showing, Lost }

        struct Spot { public bool ok; public BeachArt.Facing facing; public Vector2 target; public string place; }

        const int OrderUI = 2500;
        const int LineTexSize = 128;
        const int SparkleCount = 14, TapCount = 6;     // số lấp lánh / gợn chạm dùng luân phiên
        const float BiteIntro = 0.5f;       // thời gian (!) trước khi cá bắt đầu kéo

        /// Đang trong một lượt câu (quăng, chờ, kéo, khoe cá) – khi đó không mở được balo / cửa hàng.
        public static bool Busy { get; private set; }
        // ---- cho phần hướng dẫn trong trận (QuestUI): con cá đầu tiên ----
        /// Đang kéo con cá hướng dẫn.
        public static bool TutorialFight { get; private set; }
        /// Vạch trắng ở bên trái vùng xanh – nên GIỮ tay.
        public static bool NeedTap { get; private set; }
        /// Vạch trắng ở bên phải vùng xanh – nên THẢ tay.
        public static bool NeedRelease { get; private set; }
        /// Người chơi đang giữ tay.
        public static bool Holding { get; private set; }
        /// Cá sắp húc (cục đỏ đang chạy tới) – chạm dồn dập.
        public static bool JerkComing { get; private set; }
        /// Lượt giằng sắp tới kéo vạch về PHẢI (thì nên thả tay).
        public static bool JerkRight { get; private set; }
        /// Điểm ngay dưới thanh vòng cung (toạ độ bản đồ) – chỗ đặt bàn tay hướng dẫn.
        public static Vector2 ArcMap { get; private set; }

        PlayerController player;
        Camera cam;
        Material lit, unlit;
        Sprite[,] poses;

        CatchCardView ui;
        SpriteRenderer badge, bubble, bobber, bobberGlow, fish, fishGlow, fishShadow, line, card, floatText, hint;
        Sprite badgeA, badgeB, alertA, alertB;
        Sprite[] dots, sparkleFrames, tapFrames;
        SpriteRenderer[] taps;
        float[] tapAge;
        SpriteRenderer[] sparkles;
        float[] sparkleAge;
        Light2D bobberLight, showLight;
        Texture2D lineTex;
        SpriteRenderer arcSr;
        MaterialPropertyBlock arcProps;     // trạng thái từng khung gửi cho shader thanh kéo (Material dùng chung không bị sửa)
        readonly Dictionary<string, Sprite> textCache = new Dictionary<string, Sprite>();

        State state = State.Idle;
        float stateTime;
        Spot spot;
        BeachArt.Pose? pose;
        Vector2 bobberPos, flyFrom, fishPos, floatPos, hookPos;
        float waitDuration, nibbleTimer, pressTimer, sparkleTimer;
        float floatAge = 99f;
        readonly List<float> nibbles = new List<float>();
        Catch current;
        FishSprite currentArt;

        // ---- trạng thái kéo cá ----
        float marker, green, difficulty;
        // vùng xanh lượn: tâm, vận tốc, chỗ đến, hẹn đổi hướng, hệ số phóng vọt
        float greenC = 0.5f, greenV, greenTo = 0.5f, greenRetarget, greenDart = 1f;
        float reelT;
        float progress, jerkTimer, tapPoseT, splashTimer, fightSeed;
        bool inGreen;
        /// Con cá hướng dẫn đầu tiên: cá kéo yếu, chậm, không giật – để kịp đọc mẹo (không làm chậm cả game).
        bool tutorialFight;
        /// Số giây cần giữ trong vùng xanh để đầy thanh vàng (con cá đang kéo) · thời gian giữ liền (chuỗi).
        float holdNeed = 1f, streak;

        // =====================================================================
        static FishingController instance;
        float boatBonus;

        /// Ngắt lượt câu đang dở (ví dụ cá mập cắn thuyền). Cá đang kéo sẽ sổng.
        public static void Interrupt(string reason)
        {
            var f = instance;
            if (f == null || f.state == State.Idle || f.state == State.Showing || f.state == State.Lost) return;
            if (f.state == State.Fight || f.state == State.Bite) f.ShowFloat(reason, C(255, 140, 110), f.player.MapPos);
            WaterSurface.Splash(f.bobberPos, 0.5f, 3);
            f.SetState(State.Idle);
        }

        public void Build(PlayerController p, Camera camera, Material litMat, Material unlitMat)
        {
            player = p; cam = camera; lit = litMat; unlit = unlitMat;
            instance = this;
            Busy = false;

            // hình đã xuất PNG (BienDao/Dựng lại (đã chạy)/Xuất hình câu cá); chưa xuất thì tạm vẽ bằng code
            var art = FishingArtAsset.Get;
            poses = FishingArtAsset.LoadPoses();
            badgeA = art != null ? art.rodBadge : FishArt.RodBadge(false);
            badgeB = art != null ? art.rodBadgeGlow : FishArt.RodBadge(true);
            dots = art != null ? art.bubbleDots : new[] { FishArt.BubbleDots(1), FishArt.BubbleDots(2), FishArt.BubbleDots(3) };
            alertA = art != null ? art.alert : FishArt.BubbleAlert(false);
            alertB = art != null ? art.alertFlash : FishArt.BubbleAlert(true);
            sparkleFrames = art != null ? art.sparkle : FishArt.Sparkle();

            // bộ object hình: có FishingRig trong scene (menu BienDao/Đưa vào scene/Bộ câu cá) thì dùng, không thì tự dựng như cũ
            bool useRig = rig != null && rig.IsComplete(SparkleCount, TapCount);
            if (useRig) AdoptRig(); else FallbackRig();

            Sprite bobGlowSprite;
            if (art != null) { bobber.sprite = art.bobber; bobGlowSprite = art.bobberGlow; }
            else bobber.sprite = BeachArt.Bobber(out bobGlowSprite);
            bobberGlow.sprite = bobGlowSprite;

            moodAngry = art != null ? art.moodAngry : FishArt.MoodAngry();
            moodSleep = art != null ? art.moodSleep : FishArt.MoodSleep();

            ui = CatchCardView.Instance;                       // thẻ cá + nhắc + chữ nổi trên Canvas (menu 11); null = vẽ bằng code như cũ
            if (ui == null) hint.sprite = UiKit.TipSprite(new[] { "Chạm hoặc giữ để kéo!" }, C(255, 226, 120));     // ô nền tối: đọc rõ trên cát / nước
            tapFrames = art != null ? art.tapRipple : FishArt.TapRipple();
            tapAge = new float[taps.Length];
            for (int i = 0; i < tapAge.Length; i++) tapAge[i] = 99f;
            sparkleAge = new float[sparkles.Length];
            for (int i = 0; i < sparkleAge.Length; i++) sparkleAge[i] = 99f;

            SetLight(bobberLight, art != null ? art.bobberLightCookie : null, 10, new Color(1f, 0.3f, 0.3f));
            SetLight(showLight, art != null ? art.showLightCookie : null, 34, new Color(1f, 0.94f, 0.82f));
        }

        /// Dùng object có sẵn trong scene; chỉ đặt lại vật liệu / lớp vẽ cho y hệt bản dựng bằng code.
        void AdoptRig()
        {
            badge = Adopt(rig.badge, unlit, OrderUI);
            bubble = Adopt(rig.bubble, unlit, OrderUI + 1);
            floatText = Adopt(rig.floatText, unlit, OrderUI + 2);
            bobber = Adopt(rig.bobber, lit, BeachLayout.OrderBobber);
            bobberGlow = Adopt(rig.bobberGlow, unlit, BeachLayout.OrderBobber + 1);
            fishShadow = Adopt(rig.fishShadow, lit, BeachLayout.OrderBobber - 1);
            fish = Adopt(rig.caughtFish, lit, 0);
            fishGlow = Adopt(rig.caughtFishGlow, unlit, 0);
            mood = Adopt(rig.fightMood, unlit, OrderUI);
            hint = Adopt(rig.tapHint, unlit, 3150);
            card = Adopt(rig.catchCard, unlit, 3200);
            taps = new SpriteRenderer[TapCount];
            for (int i = 0; i < TapCount; i++) taps[i] = Adopt(rig.tapRipples[i], unlit, 3160);
            sparkles = new SpriteRenderer[SparkleCount];
            for (int i = 0; i < SparkleCount; i++) sparkles[i] = Adopt(rig.sparkles[i], unlit, 0);
            bobberLight = rig.bobberLight;
            showLight = rig.catchSpotlight;

            // dây câu: hình vẽ lại mỗi khung vào texture động (đường nét phụ thuộc cần/phao/cá lúc đó) nên không thể là PNG tĩnh.
            // Object + SpriteRenderer có sẵn trong rig; chỉ texture động được tạo lúc chạy rồi gán vào renderer đó.
            // Vòng kéo: shader (FightArc.mat) + PNG khung – xem SetupArc.
            lineTex = PixelCanvas.NewTexture(LineTexSize, LineTexSize);
            line = Adopt(rig.rodAndLine, lit, 0);
            line.sprite = PixelCanvas.MakeSprite(lineTex, LineTexSize / 2f, LineTexSize / 2f);

            arcSr = Adopt(rig.fightArc, unlit, OrderUI);
            SetupArc();
        }

        /// Thanh kéo: Material shader + PNG khung lấy từ 2 ô trên Systems/Fishing. Thiếu ô → báo đỏ (thanh không hiện).
        void SetupArc()
        {
            arcProps = new MaterialPropertyBlock();
            if (fightArcMaterial == null || fightArcFrame == null)
            {
                Debug.LogError("[BienDao] Systems/Fishing → Fight Arc Material / Fight Arc Frame đang trống: thanh kéo cá sẽ không hiện. "
                               + "Kéo Assets/Art/FightArc/FightArc.mat và FightArcFrame.png vào (hoặc chạy menu BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống).", this);
                return;
            }
            arcSr.sharedMaterial = fightArcMaterial;
            arcSr.sprite = fightArcFrame;
            if ((int)fightArcFrame.rect.width != FishArt.ArcW || (int)fightArcFrame.rect.height != FishArt.ArcH)
                Debug.LogWarning("[BienDao] FightArcFrame.png nên có cỡ " + FishArt.ArcW + "×" + FishArt.ArcH + " px (đang " + fightArcFrame.rect.width + "×" + fightArcFrame.rect.height + ").", fightArcFrame);
        }

        static SpriteRenderer Adopt(SpriteRenderer sr, Material m, int order)
        {
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        void SetLight(Light2D l, Sprite cookie, int fallbackRadius, Color c)
        {
            if (cookie == null && l.lightCookieSprite == null) cookie = BeachArt.LightCookie(fallbackRadius);   // fallback: chưa xuất PNG
            if (cookie != null) l.lightType = Light2D.LightType.Sprite;
            if (cookie != null) l.lightCookieSprite = cookie;
            l.color = c;
            l.intensity = 0f;   // không tắt component để Light2D giữ mesh đã dựng
        }

        /// FALLBACK: scene chưa có FishingRig (chưa chạy menu, hoặc Đảo Băng xoá World) – dựng cả bộ bằng code như bản cũ.
        void FallbackRig()
        {
            badge = MakeSr("RodBadge", unlit, OrderUI);
            bubble = MakeSr("Bubble", unlit, OrderUI + 1);
            floatText = MakeSr("FloatText", unlit, OrderUI + 2);

            bobber = MakeSr("Bobber", lit, BeachLayout.OrderBobber);
            bobberGlow = MakeSr("BobberGlow", unlit, BeachLayout.OrderBobber + 1);
            fishShadow = MakeSr("FishShadow", lit, BeachLayout.OrderBobber - 1);

            fish = MakeSr("CaughtFish", lit, 0);
            fishGlow = MakeSr("CaughtFishGlow", unlit, 0);

            lineTex = PixelCanvas.NewTexture(LineTexSize, LineTexSize);
            line = MakeSr("RodAndLine", lit, 0);
            line.sprite = PixelCanvas.MakeSprite(lineTex, LineTexSize / 2f, LineTexSize / 2f);

            arcSr = MakeSr("FightArc", unlit, OrderUI);
            SetupArc();
            mood = MakeSr("FightMood", unlit, OrderUI);

            hint = MakeSr("TapHint", unlit, 3150, cam.transform);
            taps = new SpriteRenderer[TapCount];
            for (int i = 0; i < taps.Length; i++) taps[i] = MakeSr("TapRipple", unlit, 3160, cam.transform);
            card = MakeSr("CatchCard", unlit, 3200, cam.transform);

            sparkles = new SpriteRenderer[SparkleCount];
            for (int i = 0; i < sparkles.Length; i++) sparkles[i] = MakeSr("Sparkle", unlit, 0);

            bobberLight = MakeLight("BobberLight");
            showLight = MakeLight("CatchSpotlight");
        }

        SpriteRenderer MakeSr(string n, Material m, int order, Transform parent = null)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        Light2D MakeLight(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            return go.AddComponent<Light2D>();      // cookie / màu / cường độ đặt trong SetLight
        }

        // =====================================================================
        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            Vector2 p = player.MapPos;

            bool pointer = PointerPressed(out Vector2 scr);
            Vector2 pm = pointer ? ScreenToMap(scr) : Vector2.zero;
            bool key = ActionKey();

            // một bảng UI đang mở (hoặc vừa nhận cú bấm này) thì phần câu cá không xử lý input
            bool uiOpen = InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen || AquariumUI.Inside;
            if (uiOpen || UiKit.Consumed) { pointer = false; key = false; }

            switch (state)
            {
                case State.Idle:
                    spot = uiOpen || InventoryUI.NearChest || ShopUI.Near || UpgradeUI.Near || BoatShopUI.Near || FerryUI.Near || Boat.NearBoarding
                           || (Boat.Instance != null && Boat.Instance.NearDock) ? default : FindSpot(p);
                    if (spot.ok && (key || (pointer && HitBadge(pm, p))))
                    {
                        if (Backpack.IsFull) ShowFloat("Balo đầy rồi!", C(255, 150, 120), p);
                        else StartCast();
                    }
                    break;

                case State.Windup:
                    if (stateTime >= 0.28f)
                    {
                        Rod(p, BeachArt.Pose.Hold, out _, out var tip);
                        flyFrom = tip;
                        bobberPos = tip;
                        GameAudio.Play(Sfx.Cast);
                        SetState(State.Casting);
                    }
                    break;

                case State.Casting:
                {
                    float t = Mathf.Clamp01(stateTime / 0.55f);
                    bobberPos = Arc(flyFrom, spot.target, 18f, t);
                    if (t >= 1f)
                    {
                        bobberPos = spot.target;
                        WaterSurface.Splash(bobberPos, 0.8f, 6);
                        GameAudio.Play(Sfx.Plop);
                        // hướng dẫn con cá đầu: cá cắn nhanh, khỏi chờ lâu
                        BeginWaiting(Quests.FirstFishTutorial ? Random.Range(2f, 3f) : Random.Range(2.5f, 7f) * (1f - 0.02f * Progress.Luck));
                    }
                    break;
                }

                case State.Waiting:
                    if (player.MoveInput || cancelReq) { Cancel(); break; }
                    if (nibbles.Count > 0 && stateTime >= nibbles[0])
                    {
                        nibbles.RemoveAt(0);
                        nibbleTimer = 0.3f;
                        WaterSurface.Splash(bobberPos + new Vector2(0, 1), 0.35f, 2);
                        GameAudio.Play(Sfx.Nibble);
                    }
                    if (stateTime >= waitDuration) StartBite();
                    break;

                case State.Bite:
                    FightTap(key);                       // gợn sáng chỗ chạm (vạch chưa chạy lúc cá vừa cắn)
                    UpdateHook(p);
                    if (stateTime >= (tutorialFight ? 1.2f : BiteIntro)) SetState(State.Fight);
                    break;

                case State.Fight:
                    if (FightTap(key)) TapPush();
                    UpdateFight(p, dt, FightHeld());
                    break;

                case State.FishFlying:
                {
                    float t = Mathf.Clamp01(stateTime / 0.6f);
                    fishPos = Arc(flyFrom, LiftFishPos(p, BeachArt.Pose.Lift1), 30f, t);
                    if (t >= 1f) StartShow();
                    break;
                }

                case State.Showing:
                    if (stateTime > 0.8f && pointer) UiKit.Consume();      // cú chạm đóng bảng cá không bị tính là lệnh đi tới
                    if ((stateTime > 0.8f && (key || pointer)) || stateTime > 3.6f) SetState(State.Idle);
                    break;

                case State.Lost:
                    if (stateTime >= 0.7f) SetState(State.Idle);
                    break;
            }

            nibbleTimer -= dt;
            pressTimer -= dt;
            tapPoseT -= dt;
            floatAge += dt;

            UpdatePose();
            UpdateVisuals(p + player.DrawOffset, dt);      // vẽ theo chỗ người đang hiện (đứng trên thuyền thì nhấp nhô cùng)
            Busy = state != State.Idle;
            Waiting = state == State.Waiting;
            cancelReq = false;
            BadgeShown = state == State.Idle && spot.ok;
            Biting = state == State.Bite;
            TutorialFight = tutorialFight && (state == State.Bite || state == State.Fight);
            if (state != State.Fight) { NeedTap = state == State.Bite; NeedRelease = false; JerkComing = false; Holding = false; }
            Fighting = state == State.Fight;
            ShowingCatch = state == State.Showing;
            StateTime = stateTime;
            FightProgress = state == State.Fight ? progress : 0f;
        }

        // ---- trạng thái cho phần hướng dẫn (QuestUI) ----
        /// Cá vừa cắn câu "(!)" (trước khi bắt đầu kéo).
        public static bool Biting { get; private set; }
        /// Đang kéo cá (thanh vòng cung).
        public static bool Fighting { get; private set; }
        /// Đang giơ cá khoe (thẻ thông tin).
        public static bool ShowingCatch { get; private set; }
        /// Số giây đã ở trạng thái hiện tại.
        public static float StateTime { get; private set; }
        /// Tiến độ kéo cá 0..1.
        public static float FightProgress { get; private set; }

        static bool cancelReq;
        /// Đang thả câu mà người chơi chạm / giữ để lái thuyền đi: thu câu (khung kế tiếp).
        public static void RequestCancel() => cancelReq = true;

        /// Đang thả câu chờ cá cắn (chạm để đi chỗ khác thì thu câu).
        public static bool Waiting { get; private set; }
        /// Đang hiện huy hiệu "quăng cần" trên đầu nhân vật.
        public static bool BadgeShown { get; private set; }

        // ---------------------------------------------------------------------
        void SetState(State s)
        {
            state = s;
            stateTime = 0;
            if (s == State.Idle)
            {
                player.Locked = false;
                player.PoseOverride = null;
                pose = null;
            }
        }

        void StartCast()
        {
            player.Locked = true;
            player.Facing = spot.facing;
            SetState(State.Windup);
        }

        void BeginWaiting(float duration)
        {
            waitDuration = duration;
            nibbles.Clear();
            int n = Random.Range(0, 3);
            for (int i = 0; i < n; i++) nibbles.Add(Random.Range(0.8f, Mathf.Max(0.9f, duration - 0.6f)));
            nibbles.Sort();
            SetState(State.Waiting);
        }

        void Cancel()
        {
            WaterSurface.Splash(bobberPos, 0.3f, 2);
            GameAudio.Play(Sfx.SplashSmall, 0.4f);
            SetState(State.Idle);
        }

        // =====================================================================
        //  KÉO CÁ
        // =====================================================================
        void StartBite()
        {
            // câu trên thuyền: thuyền cộng may mắn (không cộng sức cần); càng ra vùng xa càng dễ gặp cá khổng lồ
            var boat = Boat.Instance;
            bool offshore = spot.place == "Ngoài khơi" && boat != null && boat.InBoat;
            boatBonus = offshore ? boat.FishingBonus : 0f;
            float[] zoneGiant = { 1.6f, 2.4f, 3.4f, 4.6f };
            float giant = spot.place == "Nhà bè" ? 1.6f : offshore ? zoneGiant[boat.Zone] : 1f;
            // ngoài khơi: bộ cá theo vùng biển, nơi câu ghi tên vùng (Biển khơi, Vực thẳm…)
            int seaZone = offshore ? Mathf.Clamp(boat.Zone, 0, SeaZones.Names.Length - 1) : 0;
            int fishZone = spot.place == LakePlace ? FishData.LakeZone() : FishData.FishZoneFor(seaZone, offshore);
            string place = offshore ? SeaZones.Names[seaZone] : spot.place;
            // +10% thuyền = +1 cấp may mắn; pity: bảo đảm Sử thi / Huyền thoại sau chuỗi cá nhỏ
            current = FishData.Roll(place, Progress.Luck + boatBonus * 10f, giant, fishZone, -1, Progress.PityCount);
            if (DevEpicLegendTest && !Quests.FirstFishTutorial)                                  // THỬ NGHIỆM: Sử thi ↔ Huyền thoại luân phiên
            {
                devNextLegend = !devNextLegend;
                current = FishData.Roll(place, Progress.Luck + boatBonus * 10f, giant, fishZone,
                                        devNextLegend ? (int)Rarity.Legendary : (int)Rarity.Epic);
            }
            if (DevHardestTest && !Islands.IsIce && fishZone == 0) current = DevHardest(place);
            else if (Quests.FirstFishTutorial) current = EasyFish(place, fishZone);              // con đầu tiên: cá nhỏ, dễ kéo
            else
            {
                // mở màn: con thứ 5 Cực hiếm Cá Ngừ Vây Vàng, con thứ 6 Huyền thoại Cá Đèn Lồng – loài + cỡ cố định để tiền
                // chắc chắn (412 + 725 xu): thêm 1 con nữa là đủ mua Cần thường. Trận kéo như thường, sổng là mất suất.
                int st = Progress.TakeStarterFish();
                if (st > 0)
                {
                    var sp = FishData.Of(st == 1 ? starterEpic : starterLegend);
                    if (sp == null) AssetLink.Missing("Systems/Fishing → " + (st == 1 ? "Starter Epic" : "Starter Legend"));
                    else current = FishData.Make(sp, st == 1 ? starterEpicCm : starterLegendCm, place, false);
                }
            }
            if (!Quests.FirstFishTutorial && current.Species.Rarity < Rarity.Epic) Progress.AddPity();   // trượt: tăng bảo đảm
            currentArt = FishData.Sized(current.Species, current.Cm);

            // lực giằng: sức con cá (loài × cỡ) so với sức cần đang dùng – xem FightStyle
            int rar = (int)current.Species.Rarity;
            jerkPower = FightStyle.JerkPower(current, Progress.RodPower);
            difficulty = Mathf.Clamp01(jerkPower * FightStyle.ArcDeg / FightStyle.MaxJerkDeg);   // 0..1: độ mạnh cú giật (rung, nước bắn)
            green = FightStyle.R(rar).greenWidth;                     // vùng xanh theo độ hiếm
            greenC = greenTo = 0.5f; greenV = 0f; greenRetarget = Random.Range(0.6f, 1.2f); greenDart = 1f;
            marker = 0.5f - green / 2f - 0.03f;
            markerVel = 0f; knockVel = 0f;
            progress = 0.5f;                                   // thanh thời gian bắt đầu ở giữa
            inGreen = false;
            jerkTimer = Random.Range(0.4f, 0.9f);             // đợt giằng đầu tới sớm: con nào cũng giằng ít nhất một đợt
            burstsDone = 0;
            wave = 0; waveLeft = FightStyle.WaveBursts(current.Species.Rarity, 0); tiredT = 0f; calmGlow = 0f;
            jerksLeft = 0; jerkWarn = 0f; jerkFlash = 0f; hookYank = 0f; arcJolt = 0f; burstEndT = 0f;
            splashTimer = 0;
            fightSeed = Random.value * 100f;
            hookPos = bobberPos;
            // giữ trong vùng xanh tổng cộng holdNeed giây (nửa thanh) là kéo được cá
            // thời gian kéo theo độ hiếm 6/7/8/9/10 giây (chơi khéo, giữ liền tay): holdNeed = 1,5·T − 0,25 vì chuỗi giữ liền làm thanh chạy nhanh tới ×1,5
            holdNeed = 1.5f * FightStyle.R(rar).holdSeconds - 0.25f;
            escapeTime = FightStyle.R(rar).escapeSeconds;        // ở ngoài vùng xanh liền chừng này giây (từ giữa) thì cá sổng
            streak = 0f;
            tutorialFight = Quests.FirstFishTutorial;
            if (tutorialFight)
            {
                // con cá hướng dẫn: đủ nhịp của trận thật nhưng nhẹ – 2 cú mở màn (≈13° / 10°), một cơn điên ngắn (mặt GIẬN),
                // rồi cá mệt (mặt NGỦ, kéo nhanh). Vùng xanh rộng, lâu sổng – học cơ chế, khó thua.
                green = Mathf.Max(green, 0.46f);       // vùng xanh rộng
                marker = 0.42f;                        // bắt đầu gần vùng xanh
                escapeTime = 6f;
                jerkPower = FightStyle.T.tutorialJerkDeg / FightStyle.ArcDeg;
                waveLeft = 2;                          // cơn điên: lượt mở màn + 1 lượt
            }

            WaterSurface.Splash(bobberPos, 1f, 10);
            GameAudio.Play(Sfx.Bite);
            SetState(State.Bite);
        }

        /// Cá dễ nhất của vùng (loài thường, nhẹ nhất), cỡ nhỏ – dùng cho con cá hướng dẫn đầu tiên.
        static Catch EasyFish(string place, int zone)
        {
            FishSpecies best = null;
            foreach (var s in FishData.All)
            {
                if (s.Hunted || s.Zone != zone || s.Rarity != Rarity.Common) continue;
                if (best == null || s.KgAtMax < best.KgAtMax) best = s;
            }
            if (best == null) return FishData.Roll(place, 0f, 1f, zone);
            int cm = Mathf.RoundToInt(Mathf.Lerp(best.MinCm, best.MaxCm, 0.3f));
            return FishData.Make(best, cm, place, false);
        }

        // ---- THỬ NGHIỆM: mọi lần cắn câu ở vùng nước nông (bờ, bến, nhà bè, thuyền gần bờ – đảo 1) đều là con cá
        //      KHÓ KÉO NHẤT của vùng (sức kéo lớn nhất khi to tối đa) – để thử cơ chế kéo mới. Tắt trước khi phát hành! ----
        public static bool DevHardestTest = false;

        // ---- THỬ NGHIỆM: mọi lần cắn câu (mọi vùng nước, trừ con cá hướng dẫn đầu tiên) là cá Sử thi hoặc Huyền thoại, 50/50.
        //      Tắt (false) trước khi phát hành! ----
        public static bool DevEpicLegendTest = false;
        static bool devNextLegend = true;     // lần đầu ra Sử thi, sau đó luân phiên

        static Catch DevHardest(string place)
        {
            FishSpecies best = null; float bestPow = -1f;
            foreach (var s in FishData.All)
            {
                if (s.Hunted || s.Zone != 0) continue;
                float pw = FishData.Power(FishData.Make(s, Mathf.RoundToInt(s.MaxCm), place, true));
                if (pw > bestPow) { bestPow = pw; best = s; }
            }
            if (best == null) return FishData.Roll(place, 0f, 1f, 0);
            return FishData.Make(best, Mathf.RoundToInt(Random.Range(best.MinCm, best.MaxCm)), place, false);
        }

        // Kéo cá kiểu mới:
        //  - Vạch trắng có quán tính: mỗi cú chạm đẩy nhẹ sang phải rồi lướt chậm dần (không nhảy cả cục); thả tay thì trôi từ từ về trái.
        //  - Cá giật theo ĐỢT (1–4 cú liền, cá càng khoẻ càng nhiều): báo trước ~0,35 giây (thanh nháy đỏ, nước bắn) rồi mỗi cú
        //    hất vạch mạnh về trái → phải chạm liên tục để giữ lại.
        //  - Thanh thời gian bắt đầu ở GIỮA: vạch trong vùng xanh → chạy sang phải (xanh dần, đầy = được cá);
        //    ngoài vùng xanh → lùi về trái (đỏ dần, hết = cá sổng). Luôn thấy mình đang thắng hay thua bao nhiêu.
        float markerVel, jerkPower, jerkWarn, jerkFlash, escapeTime;
        // cú húc của cá: vận tốc riêng, tắt rất nhanh → vạch bị giật phăng ~0,12 giây rồi dừng (tổng quãng = góc húc)
        float knockVel, openingKnock;
        int burstDir = -1;                    // lượt giằng này kéo vạch về: -1 trái · +1 phải
        int jerksLeft;
        // ---- "cá đang giằng mồi": các cục phình đỏ chạy dọc thanh tới húc vạch trắng (mỗi cục = một cú giật),
        //      bị húc thì viền thanh tỏa đỏ, dây bị kéo phăng, thanh rung, màn hình rung, điện thoại rung ----
        // Cục đỏ chạy ĐỀU, cùng một tốc độ cho cả hai chiều (thanh/giây – 1 = cả bề ngang thanh); không phụ thuộc vạch trắng hay
        // vùng xanh đang di chuyển. Cú giật xảy ra đúng lúc cục chạm vạch trắng.
        readonly float[] bulgeStart = new float[4];
        readonly float[] bulgeU = new float[4];
        int bulgeN, burstTotal, burstsDone;
        float burstT;
        float hookYank, arcJolt, burstEndT;
        // ---- nhịp điên → mệt: wave = cơn điên thứ mấy (0 = đầu trận, mạnh nhất), waveLeft = còn mấy lượt giằng, tiredT > 0 = đang mệt ----
        int wave, waveLeft;
        float tiredT, calmGlow;
        SpriteRenderer mood;
        Sprite[] moodAngry, moodSleep;
        bool Tired => tiredT > 0f;
        bool burstDropped;                    // trong đợt giật vạch có bị hất ra khỏi vùng xanh không

        /// Vùng xanh lượn trái phải khó đoán: chọn chỗ đến mới sau mỗi ~1–2 giây, đôi khi phóng vọt; điên lượn gắt, ngủ gần như đứng yên.
        void UpdateGreen(float dt)
        {
            int r = (int)current.Species.Rarity;
            if (Tired)
            {
                // cá mệt: thôi lượn, trôi chậm dần về giữa thanh, chỉ đung đưa nhẹ; hết mệt thì sớm chọn chỗ mới
                greenTo = 0.5f + FightStyle.T.tiredWobble * Mathf.Sin(Time.time * 1.3f + fightSeed);
                greenDart = 1f;
                greenRetarget = Random.Range(0.3f, 0.6f);
            }
            else greenRetarget -= dt;
            int calm = Mathf.Min(wave, FightStyle.WaveSteps - 1);      // số lần đã ngủ: cá dịu dần
            if (greenRetarget <= 0f)
            {
                float half = (0.5f - green / 2f) * FightStyle.RangeByWave(calm);  // chỉ lượn quanh giữa thanh, hẹp dần
                greenTo = 0.5f + Random.Range(-half, half);
                greenRetarget = FightStyle.R(r).greenRetarget * Random.Range(0.6f, 1.4f);
                greenDart = !tutorialFight && calm == 0 && Random.value < FightStyle.R(r).greenDart ? FightStyle.T.dartMul : 1f;
            }
            float mood = Tired ? FightStyle.T.tiredSwim : FightStyle.T.rageSwim * FightStyle.SwimByWave(calm);
            float spd = FightStyle.R(r).greenSpeed * mood * greenDart * (tutorialFight ? 0.6f : 1f);
            float want = Mathf.Clamp((greenTo - greenC) * 3f, -spd, spd);
            greenV += (want - greenV) * Mathf.Min(1f, dt * 4f);
            greenC = Mathf.Clamp(greenC + greenV * dt, green / 2f, 1f - green / 2f);
        }

        /// Một cú chạm: đẩy vạch một nhịp sang phải + tiếng "rì rì" (vẫn giữ kiểu bấm cùng với kiểu giữ).
        void TapPush()
        {
            markerVel += FightStyle.T.tapPush * FightStyle.T.markerDrag;      // tổng quãng lướt ≈ TapPush
            GameAudio.Play(Sfx.Reel, 1f, 0f, 0.95f + 0.15f * Mathf.Clamp01(progress));
            reelT = 0.14f;                                                  // giữ tiếp thì tiếng rì rì nối liền, không dồn
            pressTimer = 0.1f; tapPoseT = 0.14f;
        }

        void UpdateFight(Vector2 p, float dt, bool held)
        {
            // GIỮ tay: vạch tăng tốc sang phải · THẢ: chậm lại rồi trôi về trái (có quán tính)
            Holding = held;
            markerVel += (held ? FightStyle.T.holdAccel : -FightStyle.T.releaseGravity) * dt;
            if (held)
            {
                pressTimer = 0.1f; tapPoseT = 0.14f;
                reelT -= dt;
                if (reelT <= 0f)
                {
                    GameAudio.Play(Sfx.Reel, 0.8f, 0f, 0.95f + 0.15f * Mathf.Clamp01(progress));   // "rì rì" liên tục khi giữ
                    reelT = 0.14f;
                }
            }
            else reelT = 0f;
            UpdateGreen(dt);

            // cá giật theo đợt: báo trước → vài cú liền
            jerkFlash = Mathf.Max(0f, jerkFlash - dt);
            {
                if (Tired)
                {
                    // cá mệt: nằm im; hết mệt thì hồi sức – cơn điên mới (yếu hơn 20%)
                    tiredT -= dt;
                    if (tiredT <= 0f)
                    {
                        tiredT = 0f;
                        wave++;
                        waveLeft = FightStyle.WaveBursts(current.Species.Rarity, wave);
                        jerkTimer = FightStyle.T.wakeDelay;
                        hookYank = Mathf.Max(hookYank, 0.5f);
                        WaterSurface.Splash(hookPos, 0.7f, 5);
                    }
                }
                else if (jerksLeft == 0)
                {
                    jerkTimer -= dt;
                    if (jerkTimer <= 0f)
                    {
                        bool opening = wave == 0 && burstsDone == 0;      // lượt giằng đầu tiên của trận: luôn 2 cú
                        jerksLeft = opening ? FightStyle.T.openingJerks : FightStyle.BurstJerks(current.Species.Rarity);
                        // cá giằng về CẢ HAI phía: mỗi lượt chọn ngẫu nhiên; cục đỏ chạy tới từ phía ngược lại (nhìn là biết)
                        burstDir = Random.value < 0.5f ? -1 : 1;
                        // các cục xuất phát từ mép thanh (phía ngược hướng giật), nối đuôi nhau cách 0,28–0,42 giây đường chạy
                        burstT = 0f; burstTotal = jerksLeft;
                        float gap = 0f;
                        for (int k = 0; k < jerksLeft; k++) { bulgeStart[k] = burstDir < 0 ? 1f + gap : -gap; gap += FightStyle.T.bulgeSpeed * Random.Range(FightStyle.T.bulgeGapSeconds.x, FightStyle.T.bulgeGapSeconds.y); }
                        jerkWarn = 1f;
                        burstDropped = false;
                        hookYank = Mathf.Max(hookYank, 0.35f);        // dây giật nhẹ một cái: cá bắt đầu giằng
                        WaterSurface.Splash(hookPos, 0.5f, 3);
                    }
                }
                else
                {
                    burstT += dt;
                    int done = burstTotal - jerksLeft;
                    float left2Hit = BulgeToHit(done);                 // quãng còn lại tới vạch trắng
                    jerkWarn = done == 0 ? Mathf.Max(0f, left2Hit / FightStyle.T.bulgeSpeed) : 0f;
                    if (left2Hit <= 0f)
                    {
                        // cú đầu tiên của trận mạnh thêm 40%
                        // lượt mở màn: cú đầu ×2,16 (trần 35°), cú hai = đúng 80% cú đầu
                        bool opening = wave == 0 && burstsDone == 0;
                        float knock;
                        if (opening && done == 1) knock = openingKnock * FightStyle.T.openingSecondShare;
                        else
                        {
                            float mul = FightStyle.WaveMul(current.Species.Rarity, wave) * (opening ? FightStyle.T.openingKnockMul : 1f);
                            knock = Mathf.Min(FightStyle.MaxJerkDeg / FightStyle.ArcDeg, jerkPower * mul * Random.Range(0.8f, 1.2f));
                            if (opening) openingKnock = knock;
                        }
                        knockVel += burstDir * knock * FightStyle.T.knockDamp;      // giật phăng về phía lượt này (cơn đầu gắt nhất, các cơn sau yếu dần)
                        GameAudio.Play(Sfx.Jerk, 0.6f + 0.6f * Mathf.Clamp01(knock * FightStyle.ArcDeg / FightStyle.MaxJerkDeg));
                        jerkFlash = 0.18f;
                        hookYank = 1f;                                 // cá kéo dây phăng ra xa một đoạn
                        arcJolt = 1f;                                  // thanh rung ngang
                        CameraFollow.Shake(0.18f + 0.22f * difficulty);
                        // rung điện thoại theo đúng cú húc này: 50 ms (cú nhẹ) → 130 ms (cú 35°) – cơn điên đầu rung mạnh nhất
                        WebBridge.Vibrate(Mathf.RoundToInt(50f + 80f * Mathf.Clamp01(knock * FightStyle.ArcDeg / FightStyle.MaxJerkDeg)));
                        WaterSurface.Splash(hookPos, 0.8f + difficulty, 6);
                        jerksLeft--;
                        if (jerksLeft == 0)
                        {
                            burstsDone++;
                            if (--waveLeft <= 0) tiredT = FightStyle.TiredSeconds();     // hết cơn điên → mệt
                            else jerkTimer = FightStyle.RageGap(current.Species.Rarity);
                            burstEndT = 0.35f;                         // xem có giữ được không sau cú cuối
                        }
                    }
                }
            }

            // sau đợt giật: vẫn giữ được trong vùng xanh suốt đợt → khen một câu (thắng từng hiệp)
            if ((jerksLeft > 0 && jerkWarn <= 0f) || burstEndT > 0f) { if (!inGreen) burstDropped = true; }
            if (burstEndT > 0f)
            {
                burstEndT -= dt;
                if (burstEndT <= 0f && !burstDropped && inGreen) ShowFloat("Giữ chắc!", C(150, 240, 130), player.MapPos);
            }
            hookYank = Mathf.Max(0f, hookYank - dt * 4f);
            arcJolt = Mathf.Max(0f, arcJolt - dt * 6f);

            markerVel *= Mathf.Exp(-FightStyle.T.markerDrag * dt);
            knockVel *= Mathf.Exp(-FightStyle.T.knockDamp * dt);
            marker += (markerVel + knockVel) * dt;
            if (marker <= 0f) { marker = 0f; if (markerVel < 0f) markerVel = 0f; knockVel = 0f; }
            if (marker >= 1f) { marker = 1f; if (markerVel > 0f) markerVel = 0f; knockVel = 0f; }

            inGreen = Mathf.Abs(marker - greenC) <= green / 2f;
            NeedTap = marker < greenC - green * 0.3f;                   // bên trái / sát mép trái vùng xanh: giữ tay
            NeedRelease = marker > greenC + green * 0.3f;               // bên phải / sát mép phải: thả tay
            JerkComing = jerksLeft > 0;
            JerkRight = burstDir > 0;
            // chuỗi: giữ liền trong vùng xanh thì thanh chạy sang phải nhanh dần (×1 → ×1,5 sau FightStyle.T.streakFull giây)
            streak = inGreen ? streak + dt : 0f;
            float combo = 1f + FightStyle.T.streakBonus * Mathf.Clamp01(streak / FightStyle.T.streakFull);
            if (Tired) combo *= FightStyle.TiredFill(current.Species.Rarity);            // cá mệt: kéo nhanh hơn
            calmGlow = Mathf.MoveTowards(calmGlow, Tired ? 1f : 0f, dt * 4f);
            // tụt khi ra ngoài vùng xanh: Sử thi / Huyền thoại = đúng tốc độ thanh đầy lúc cá ngủ (đủ chuỗi), đều suốt trận
            float drainRate = !tutorialFight && FightStyle.SleepRateDrain(current.Species.Rarity)
                ? FightStyle.TiredFill(current.Species.Rarity) * (1f + FightStyle.T.streakBonus) * 0.5f / holdNeed
                : 0.5f / escapeTime;
            progress += inGreen ? dt * combo * 0.5f / holdNeed : -dt * drainRate;
            // chưa giằng xong đợt nào thì chưa lên bờ được (thanh dừng sát vạch đích, chờ hết đợt)
            if (burstsDone == 0 && progress > 0.96f) progress = 0.96f;

            UpdateHook(p);
            splashTimer -= dt;
            if (splashTimer <= 0)
            {
                splashTimer = Tired ? 0.9f : inGreen ? 0.22f : 0.4f;
                if (Tired) WaterSurface.Splash(hookPos, 0.25f, 1);                            // cá mệt: nước gần như lặng
                else WaterSurface.Splash(hookPos, inGreen ? 0.6f : 0.4f, inGreen ? 3 : 2);
            }

            if (progress <= 0f) { progress = 0f; Lose(p, -1); return; }
            if (progress >= 1f)
            {
                flyFrom = hookPos;
                fishPos = hookPos;
                float big = Mathf.Clamp(currentArt.W / 26f, 1f, 2.4f);
                WaterSurface.Splash(hookPos, 1.4f * big, Mathf.RoundToInt(18 * Mathf.Min(2f, big)));
                GameAudio.Play(Sfx.SplashBig, Mathf.Clamp(0.6f + 0.25f * big, 0.6f, 1.1f));
                SetState(State.FishFlying);
            }
        }

        /// Vị trí con cá dưới nước: càng kéo được nhiều càng về gần, vùng vẫy qua lại.
        void UpdateHook(Vector2 p)
        {
            if (spot.place == LakePlace)
            {
                // lỗ băng: cá giật dây ngay dưới miệng lỗ, phao chỉ rung tại chỗ
                float tt = Time.time;
                hookPos = spot.target + new Vector2(Mathf.Round(Mathf.Sin(tt * 7f + fightSeed) * 2f), Mathf.Round(Mathf.Sin(tt * 5.3f) * 0.8f));
                return;
            }
            Vector2 away = (spot.target - p).normalized;
            Vector2 near = p + away * Mathf.Min(18f, Vector2.Distance(p, spot.target));
            Vector2 h = Vector2.Lerp(spot.target, near, Mathf.Clamp01(progress) * 0.65f);
            Vector2 side = new Vector2(-away.y, away.x);
            float time = Time.time;
            h += side * Mathf.Sin(time * 2.6f + fightSeed) * (3f + 4f * difficulty) * (1f - 0.7f * calmGlow);   // cá mệt: vẫy yếu
            h += away * (greenC - marker) * 10f;
            h += away * hookYank * 7f;                          // cá giằng: dây bị kéo phăng ra xa
            hookPos = new Vector2(Mathf.Round(h.x), Mathf.Round(h.y));
        }

        void Lose(Vector2 p, int side)
        {
            if (side > 0) ShowFloat("Đứt dây!", C(255, 110, 96), p);
            else ShowFloat("Cá sổng mất rồi!", C(255, 168, 90), p);
            WaterSurface.Splash(hookPos, 1.2f, 12);
            GameAudio.Play(Sfx.Escape);
            SetState(State.Lost);
        }

        void StartShow()
        {
            Backpack.Add(current);
            Quests.OnCatch(Boat.Instance != null && Boat.Instance.InBoat);
            // album: loài mới → chấm đỏ trên nút album + chữ nổi
            if (Progress.RecordCatch(current))
            {
                AlbumUI.MarkNew();
                ShowFloat("Loài mới! Đã ghi vào album", C(255, 220, 110), player.MapPos + new Vector2(0, -34));
            }
            if (ui != null) ui.ShowCard(current);
            else
            {
                if (card.sprite != null)
                {
                    Destroy(card.sprite.texture);
                    Destroy(card.sprite);
                }
                card.sprite = FishArt.CatchCard(current);
            }
            GameAudio.Play(current.Species.Rarity >= Rarity.Rare ? Sfx.CatchRare : Sfx.Catch);
            if (current.Species.Rarity >= Rarity.Epic) Progress.ResetPity();         // câu ĐƯỢC cá lớn: bộ đếm bảo đảm về 0
            sparkleTimer = 0;
            SetState(State.Showing);
        }

        void UpdatePose()
        {
            switch (state)
            {
                case State.Windup: pose = BeachArt.Pose.Windup; break;
                case State.Casting:
                case State.Waiting:
                case State.Bite:
                case State.Lost: pose = BeachArt.Pose.Hold; break;
                case State.Fight:
                    if (inGreen) pose = Mathf.FloorToInt(stateTime / 0.13f) % 2 == 0 ? BeachArt.Pose.Pull1 : BeachArt.Pose.Pull2;
                    else pose = tapPoseT > 0 ? BeachArt.Pose.Pull1 : BeachArt.Pose.Hold;
                    break;
                case State.FishFlying: pose = BeachArt.Pose.Pull2; break;
                case State.Showing: pose = Mathf.FloorToInt(stateTime / 0.3f) % 2 == 0 ? BeachArt.Pose.Lift1 : BeachArt.Pose.Lift2; break;
                default: pose = null; break;
            }
            // đang ném lao trên boong: để Harpoon giữ tư thế
            player.PoseOverride = pose.HasValue ? poses[(int)player.Facing, (int)pose.Value] : Harpoon.PoseActive ? player.PoseOverride : null;
        }

        // =====================================================================
        //  ĐIỂM CÂU
        // =====================================================================
        static Spot FindSpot(Vector2 p)
        {
            // trên thuyền: chỉ câu được khi thuyền đã dừng hẳn; thả về phía mặt nước trống
            var boat = Boat.Instance;
            if (boat != null && boat.InBoat)
            {
                if (!boat.CanFish) return new Spot();
                // quăng sang MẠN thuyền (vuông góc thân, ra phía biển), không quăng qua mũi / ca-bin
                Spot s;
                Vector2 d = boat.FishDir;
                float min = boat.FishMin;
                if ((s = TryRange(FacingOf(d), p, d, min, min + 28f)).ok) return Named(s, "Ngoài khơi");
                if ((s = TryRange(FacingOf(-d), p, -d, min, min + 28f)).ok) return Named(s, "Ngoài khơi");
                return new Spot();
            }
            if (Lighthouse.Instance != null && Lighthouse.InArea(p.x, p.y)) return new Spot();     // đảo hải đăng: chưa câu ở đây
            return FindSpotOnLand(p);
        }

        public const string LakePlace = "Hồ băng";

        /// Đứng ở điểm p trên bờ / sàn gỗ thì có câu được không (mũi tên nhiệm vụ tìm mép nước gần nhất).
        public static bool CanFishFrom(Vector2 p) => FindSpotOnLand(p).ok;

        static Spot FindSpotOnLand(Vector2 p)
        {
            // Đảo Băng: đứng cạnh một lỗ câu trên hồ băng thì thả câu thẳng xuống lỗ
            if (Islands.IsIce)
            {
                Vector2 best = default;
                float bd = 1e9f;
                foreach (var h in BeachLayout.IceHoles)
                {
                    float d = Vector2.Distance(p, h);
                    if (d < bd) { bd = d; best = h; }
                }
                if (bd < 22f)
                {
                    Vector2 dv = best - p;
                    var f = Mathf.Abs(dv.x) > Mathf.Abs(dv.y) * 1.2f ? (dv.x > 0 ? BeachArt.Facing.Right : BeachArt.Facing.Left)
                                                                      : (dv.y < 0 ? BeachArt.Facing.Up : BeachArt.Facing.Down);
                    return new Spot { ok = true, facing = f, target = best, place = LakePlace };
                }
            }
            var deck = BeachLayout.DeckAt(p.x, p.y);
            if (deck != null)
            {
                // đang đứng sát mép nào của sàn thì quăng câu về hướng đó
                Spot s;
                if (AtEdge(p, 0, -9) && (s = Try(BeachArt.Facing.Up, p, new Vector2(0, -1), 44)).ok) return Named(s, deck.Place);
                if (AtEdge(p, 0, 9) && (s = Try(BeachArt.Facing.Down, p, new Vector2(0, 1), 40)).ok) return Named(s, deck.Place);
                if (AtEdge(p, -7, 0) && (s = Try(BeachArt.Facing.Left, p, new Vector2(-1, -0.15f), 36)).ok) return Named(s, deck.Place);
                if (AtEdge(p, 7, 0) && (s = Try(BeachArt.Facing.Right, p, new Vector2(1, -0.15f), 36)).ok) return Named(s, deck.Place);
                return new Spot();
            }
            if (p.y - BeachLayout.Shore(p.x) <= 13)
                return Named(Try(BeachArt.Facing.Up, p, new Vector2(0, -1), 44), Islands.IsIce ? "Bờ băng" : "Bãi cát");
            return new Spot();
        }

        static bool AtEdge(Vector2 p, float dx, float dy) => !BeachLayout.OnDock(p.x + dx, p.y + dy);

        static Spot Named(Spot s, string place) { s.place = place; return s; }

        static BeachArt.Facing FacingOf(Vector2 d) =>
            Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? (d.x >= 0f ? BeachArt.Facing.Right : BeachArt.Facing.Left)
                                             : (d.y >= 0f ? BeachArt.Facing.Down : BeachArt.Facing.Up);

        /// Như Try nhưng phao rơi trong khoảng [min, max] tính từ người (thuyền to: phải qua khỏi mạn).
        static Spot TryRange(BeachArt.Facing f, Vector2 p, Vector2 dir, float min, float max)
        {
            for (float d = max; d >= min; d -= 6f)
            {
                Vector2 t = p + dir * d;
                t = new Vector2(Mathf.Round(t.x), Mathf.Round(t.y));
                if (BeachLayout.OpenWater(t.x, t.y)) return new Spot { ok = true, facing = f, target = t };
            }
            return new Spot();
        }

        static Spot Try(BeachArt.Facing f, Vector2 p, Vector2 dir, float dist)
        {
            for (float d = dist; d >= 20; d -= 8)
            {
                Vector2 t = p + dir * d;
                t = new Vector2(Mathf.Round(t.x), Mathf.Round(t.y));
                if (BeachLayout.OpenWater(t.x, t.y)) return new Spot { ok = true, facing = f, target = t };
            }
            return new Spot();
        }

        // =====================================================================
        //  INPUT
        // =====================================================================
        public static bool PointerPressed(out Vector2 screen)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                screen = touch.primaryTouch.position.ReadValue();
                return !Beach.UI.UiCanvas.Blocks(screen);      // chạm trúng giao diện Canvas: không tính cho thế giới game
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screen = mouse.position.ReadValue();
                return !Beach.UI.UiCanvas.Blocks(screen);
            }
            screen = default;
            return false;
        }

        static bool ActionKey()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        }

        Vector2 ScreenToMap(Vector2 s)
        {
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(s.x, s.y, -cam.transform.position.z));
            return BeachLayout.ToMap(w);
        }

        static bool HitBadge(Vector2 pm, Vector2 p)
        {
            Vector2 c = p + new Vector2(0, -36);
            return Mathf.Abs(pm.x - c.x) <= 13 && Mathf.Abs(pm.y - c.y) <= 14;
        }

        /// Một cú kéo: phím Space/E/Enter, hoặc chạm vào BẤT KỲ đâu trên màn hình.
        /// Mỗi ngón chạm mới đều được tính (gõ bằng hai ngón cũng được).
        bool FightTap(bool key)
        {
            if (InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen) return false;
            bool any = key;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.wasPressedThisFrame) continue;
                    Vector2 pos = t.position.ReadValue();
                    if (VirtualJoystick.InZone(pos)) continue;
                    any = true;
                    SpawnTap(pos);
                }
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame)
            {
                Vector2 pos = m.position.ReadValue();
                if (!VirtualJoystick.InZone(pos)) { any = true; SpawnTap(pos); }
            }
            return any;
        }

        /// Đang GIỮ để kéo: ngón tay đang chạm màn hình (ngoài vùng joystick), giữ chuột trái, hoặc giữ Space / E / Enter.
        bool FightHeld()
        {
            if (InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen) return false;
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.eKey.isPressed || kb.enterKey.isPressed)) return true;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (VirtualJoystick.InZone(t.position.ReadValue())) continue;
                    return true;
                }
            var m = Mouse.current;
            return m != null && m.leftButton.isPressed && !VirtualJoystick.InZone(m.position.ReadValue());
        }

        void SpawnTap(Vector2 screen)
        {
            int k = 0;
            for (int i = 1; i < taps.Length; i++) if (tapAge[i] > tapAge[k]) k = i;
            tapAge[k] = 0;
            Vector2 sp = UiKit.ScreenPx(cam, screen);
            taps[k].transform.localPosition = new Vector3(BeachLayout.Snap(sp.x / BeachLayout.PPU), BeachLayout.Snap(-sp.y / BeachLayout.PPU), 10);
        }

        // =====================================================================
        //  HÌNH ẢNH
        // =====================================================================
        static Vector2 Arc(Vector2 a, Vector2 b, float h, float t) =>
            Vector2.Lerp(a, b, t) + new Vector2(0, -h * 4f * t * (1 - t));

        void Rod(Vector2 p, BeachArt.Pose ps, out Vector2 hand, out Vector2 tip)
        {
            BeachArt.RodGeometry(player.Facing, ps, out hand, out tip);
            hand += p;
            tip += p;
        }

        Vector2 LiftFishPos(Vector2 p, BeachArt.Pose ps)
        {
            float halfH = current.Species != null ? currentArt.H / 2f : 6f;
            return p + new Vector2(0, BeachArt.LiftHandY(ps) - halfH + 2);
        }

        static void Place(SpriteRenderer sr, Vector2 mapPos) =>
            sr.transform.position = BeachLayout.ToWorld(mapPos);

        void UpdateVisuals(Vector2 p, float dt)
        {
            float time = Time.time;
            bool hooked = state == State.Bite || state == State.Fight;

            // ---- icon cần câu trên đầu ----
            bool showBadge = state == State.Idle && spot.ok;
            badge.enabled = showBadge && !Beach.UI.HeadBadge.Show("rod");      // icon trong prefab Player; chưa có thì vẽ icon cũ
            if (badge.enabled)
            {
                int bob = Mathf.FloorToInt(time * 2.5f) % 2;
                badge.sprite = Mathf.FloorToInt(time * 2f) % 2 == 0 ? badgeA : badgeB;
                Place(badge, p + new Vector2(0, -25 - bob));
            }

            // ---- bong bóng (...) / (!) ----
            if (state == State.Waiting)
            {
                bubble.enabled = true;
                bubble.sprite = dots[Mathf.FloorToInt(stateTime / 0.4f) % 3];
                Place(bubble, p + new Vector2(0, -24));
            }
            else if (state == State.Bite)
            {
                bubble.enabled = true;
                bool f = Mathf.FloorToInt(stateTime / 0.08f) % 2 == 0;
                bubble.sprite = f ? alertB : alertA;
                Place(bubble, p + new Vector2(f ? 1 : -1, -25));
            }
            else bubble.enabled = false;

            // ---- phao ----
            WaterSurface.BobberActive = state == State.Waiting || hooked;
            WaterSurface.BobberPos = hooked ? hookPos : bobberPos;
            WaterSurface.BobberAgitation = hooked ? 2f : nibbleTimer > 0 ? 1f : 0f;

            Vector2 bp = hooked ? hookPos : bobberPos;
            if (state == State.Waiting)
                bp.y += nibbleTimer > 0 ? (nibbleTimer > 0.15f ? 2 : 1) : Mathf.Round(Mathf.Sin(time * 2.2f) * 0.6f);
            bobber.enabled = state == State.Casting || state == State.Waiting;
            bobberGlow.enabled = bobber.enabled || hooked;
            int bOrder = state == State.Casting ? AboveHull(player.BodyOrder + 2, bp) : BeachLayout.OrderBobber;
            bobber.sortingOrder = bOrder;
            bobberGlow.sortingOrder = bOrder + 1;
            if (bobberGlow.enabled)
            {
                Place(bobber, bp);
                Place(bobberGlow, hooked ? bp + new Vector2(0, 2) : bp);
                float a = hooked ? (Mathf.FloorToInt(time * 12f) % 2 == 0 ? 0.45f : 0.8f) : 1f;
                bobberGlow.color = new Color(1, 1, 1, a);
            }
            bobberLight.transform.position = BeachLayout.ToWorld(bp);
            bobberLight.intensity = bobberGlow.enabled ? (hooked ? 0.45f : 0.75f) : 0f;

            // ---- bóng con cá dưới nước: to nhỏ đúng theo con cá đang cắn ----
            fishShadow.enabled = hooked;
            if (hooked)
            {
                fishShadow.sprite = currentArt.Sprite;
                fishShadow.color = new Color(0.02f, 0.05f, 0.12f, 0.5f);
                fishShadow.flipX = Mathf.Sin(time * 2.6f + fightSeed) > 0;
                Place(fishShadow, hookPos + new Vector2(0, 2 + Mathf.FloorToInt(time * 10f) % 2));
            }

            // ---- cần + dây ----
            bool rod = pose.HasValue && state != State.Showing;
            line.enabled = rod;
            if (rod) DrawRod(p, time);

            // ---- cá ----
            bool showFish = state == State.FishFlying || state == State.Showing;
            fish.enabled = showFish;
            fishGlow.enabled = showFish && currentArt.Glow != null;
            if (showFish)
            {
                fish.sprite = currentArt.Sprite;
                fishGlow.sprite = currentArt.Glow;
                Vector2 fp;
                if (state == State.Showing) { fp = LiftFishPos(p, pose ?? BeachArt.Pose.Lift1); fish.flipX = false; }
                else
                {
                    fp = fishPos + new Vector2(0, Mathf.FloorToInt(time * 14f) % 2);   // cá giãy
                    fish.flipX = flyFrom.x > p.x + 2;
                }
                fishGlow.flipX = fish.flipX;
                Place(fish, fp);
                Place(fishGlow, fp);
                fish.sortingOrder = AboveHull(player.BodyOrder + 3, null);
                fishGlow.sortingOrder = fish.sortingOrder + 1;
            }

            // ---- ánh sáng "khoe cá" ----
            showLight.transform.position = BeachLayout.ToWorld(p + new Vector2(0, -16));
            showLight.intensity = state == State.Showing ? Mathf.Min(0.9f, stateTime * 3f) : 0f;

            UpdateArc(p, time);
            UpdateSparkles(p, dt);
            UpdateUI(dt);

            // ---- chữ nổi ----
            floatText.enabled = floatAge < 1.4f && ui == null;
            if (ui != null && floatAge < 1.4f && ui.floatTip != null)
                ui.PlaceTip(ui.floatTip, UiKit.MapToScreenPx(cam, floatPos + new Vector2(0, -Mathf.Min(6f, Mathf.Floor(floatAge * 40f)))));
            if (floatText.enabled)
            {
                Place(floatText, floatPos + new Vector2(0, -Mathf.Min(6f, Mathf.Floor(floatAge * 40f))));     // bật lên 1 nhịp rồi đứng yên cho dễ đọc
                float a = floatAge > 1f ? 1f - (floatAge - 1f) / 0.4f : 1f;
                floatText.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }
        }

        /// Thanh vòng cung ngay trên đầu nhân vật (giữ trong khung hình khi nhân vật đứng sát mép màn hình).
        void UpdateArc(Vector2 p, float time)
        {
            bool show = state == State.Bite || state == State.Fight;
            arcSr.enabled = show;
            mood.enabled = show && state == State.Fight;
            if (!show) return;

            // shader vẽ thanh trên GPU: mỗi khung chỉ gửi trạng thái (màu / kích thước nằm trên FightArc.mat)
            bool blink = Mathf.FloorToInt(time * 10f) % 2 == 0;
            UpdateBulges();
            FishArt.SetFightArc(arcSr, arcProps, marker, green, Mathf.Clamp01(progress), inGreen, progress < 0.2f ? -1 : 0, blink,
                                streak >= FightStyle.T.streakFull, bulgeU, bulgeN, jerkFlash / 0.18f, calmGlow,
                                !tutorialFight || !(state == State.Fight || state == State.Bite) ? -1
                                : NeedTap ? Mathf.FloorToInt(time * 7f) % 4 : NeedRelease ? 4 + Mathf.FloorToInt(time * 7f) % 4 : -1,
                                greenC);

            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float halfW = BeachLayout.RefW / 2f - FishArt.ArcW / 2f - 2;
            float cx = Mathf.Clamp(Mathf.Round(p.x), camMap.x - halfW, camMap.x + halfW);
            float top = Mathf.Max(p.y - 30 - FishArt.ArcH, camMap.y - UiKit.HalfH(cam) + 22);
            // thanh hiện ra: trượt nhẹ từ dưới lên
            float k = state == State.Bite ? Mathf.Clamp01(stateTime / 0.15f) : 1f;
            top += Mathf.Round((1 - k) * 6f);
            cx += Mathf.Round(Mathf.Sin(time * 70f) * 2f * arcJolt);       // cá giật: thanh rung ngang
            arcSr.transform.position = BeachLayout.ToWorld(new Vector2(cx, top + FishArt.ArcH / 2f));
            ArcMap = new Vector2(cx, top + FishArt.ArcH + 2);

            // tâm trạng con cá ngay trên đỉnh thanh: điên = icon tức giận đỏ đập nhịp, mệt = Zzz bay lên
            if (mood.enabled)
            {
                mood.sprite = Tired ? moodSleep[Mathf.FloorToInt(time * 3f) % moodSleep.Length]
                                    : moodAngry[Mathf.FloorToInt(time * (jerksLeft > 0 ? 8f : 4f)) % moodAngry.Length];
                mood.transform.position = BeachLayout.ToWorld(new Vector2(cx, top - 7));
            }
        }

        /// Vị trí các cục phình đỏ: cả đợt xuất phát cùng lúc từ đầu PHẢI thanh, nối đuôi nhau, mỗi cục tới húc vạch trắng
        /// cú giật xảy ra đúng lúc nó chạm (chạy đều FightStyle.T.bulgeSpeed) – nhìn là biết còn mấy cú và cú tới lúc nào.
        void UpdateBulges()
        {
            bulgeN = 0;
            if (state != State.Fight || jerksLeft <= 0) return;
            // giằng về trái: cục chạy từ đầu PHẢI tới húc mép phải vạch · giằng về phải: từ đầu TRÁI tới húc mép trái
            bool left = burstDir < 0;
            float hit = BulgeHitU();
            for (int k = burstTotal - jerksLeft; k < burstTotal; k++)
            {
                float u = BulgeU(k);
                u = left ? Mathf.Max(u, hit) : Mathf.Min(u, hit);    // không chạy xuyên qua vạch
                if (u <= 1f && u >= 0f) bulgeU[bulgeN++] = u;
            }
        }

        /// Chỗ cục đỏ chạm mép vạch trắng (phía cục chạy tới).
        float BulgeHitU() => burstDir < 0 ? Mathf.Min(1f, marker + 3.5f / 103f) : Mathf.Max(0f, marker - 3.5f / 103f);
        /// Vị trí cục k sau burstT giây: chạy đều FightStyle.T.bulgeSpeed về phía vạch.
        float BulgeU(int k) => burstDir < 0 ? bulgeStart[k] - FightStyle.T.bulgeSpeed * burstT : bulgeStart[k] + FightStyle.T.bulgeSpeed * burstT;
        /// Quãng còn lại (theo bề ngang thanh) trước khi cục k chạm vạch; ≤ 0 = đã chạm.
        float BulgeToHit(int k) => burstDir < 0 ? BulgeU(k) - BulgeHitU() : BulgeHitU() - BulgeU(k);

        void UpdateSparkles(Vector2 p, float dt)
        {
            if (state == State.Showing && current.Species != null)
            {
                sparkleTimer -= dt;
                if (sparkleTimer <= 0)
                {
                    float[] interval = { 0.55f, 0.3f, 0.2f, 0.13f, 0.07f };
                    sparkleTimer = interval[(int)current.Species.Rarity];
                    for (int i = 0; i < sparkles.Length; i++)
                    {
                        if (sparkleAge[i] < 0.5f) continue;
                        sparkleAge[i] = 0;
                        Vector2 c = LiftFishPos(p, BeachArt.Pose.Lift1);
                        int rx = Mathf.Max(15, currentArt.W / 2 + 3), ry = Mathf.Max(10, currentArt.H / 2 + 2);
                        var sp = c + new Vector2(Random.Range(-rx, rx + 1), Random.Range(-ry, ry));
                        sparkles[i].transform.position = BeachLayout.ToWorld(sp);
                        Color32 col = current.Species.Rarity == Rarity.Common ? C(255, 255, 255) : FishData.RarityColor(current.Species.Rarity);
                        sparkles[i].color = col;
                        break;
                    }
                }
            }
            for (int i = 0; i < sparkles.Length; i++)
            {
                sparkleAge[i] += dt;
                bool on = sparkleAge[i] < 0.5f;
                sparkles[i].enabled = on;
                if (!on) continue;
                int f = Mathf.FloorToInt(sparkleAge[i] / 0.1f);
                int[] seq = { 0, 1, 2, 1, 0 };
                sparkles[i].sprite = sparkleFrames[seq[Mathf.Min(f, 4)]];
                sparkles[i].sortingOrder = AboveHull(player.BodyOrder + 5, null);
            }
        }

        void UpdateUI(float dt)
        {
            float halfH = cam.orthographicSize;
            float u = 1f / BeachLayout.PPU;

            // ---- dòng hướng dẫn: hiện lúc cá cắn câu và mấy giây đầu khi kéo ----
            bool showHint = tutorialFight && (state == State.Bite || (state == State.Fight && stateTime < 2.5f));   // chỉ con cá đầu
            bool hintOn = showHint && Mathf.FloorToInt(Time.time * 3f) % 3 != 2;
            if (ui != null)
            {
                hint.enabled = false;
                ui.ShowHint(hintOn, "Chạm hoặc giữ để kéo!");
                if (hintOn) ui.PlaceHint((GameSettings.UseJoystick ? VirtualJoystick.BaseSize + 30 : 64));   // trên joystick / sát đáy màn hình
            }
            else
            {
                hint.enabled = hintOn;
                if (hint.enabled)
                {
                    float y = halfH - (GameSettings.UseJoystick ? VirtualJoystick.BaseSize + 30 : 64) * u;   // trên joystick / sát đáy màn hình
                    hint.transform.localPosition = new Vector3(0, BeachLayout.Snap(-y), 10);
                }
            }

            // ---- gợn sáng ở chỗ ngón tay chạm ----
            for (int i = 0; i < taps.Length; i++)
            {
                tapAge[i] += dt;
                bool on = tapAge[i] < 0.24f;
                taps[i].enabled = on;
                if (on) taps[i].sprite = tapFrames[Mathf.Min(tapFrames.Length - 1, Mathf.FloorToInt(tapAge[i] / 0.08f))];
            }

            // ---- thẻ cá ----
            if (ui != null)
            {
                card.enabled = false;
                if (state == State.Showing) ui.PlaceCard(stateTime); else ui.HideCard();
            }
            else card.enabled = state == State.Showing;
            if (card.enabled)
            {
                float k = Mathf.Clamp01(stateTime / 0.25f);
                float ease = 1 - (1 - k) * (1 - k) * (1 - k);
                float target = halfH - 38 * u, start = halfH + 34 * u;
                card.transform.localPosition = new Vector3(0, BeachLayout.Snap(Mathf.Lerp(start, target, ease)), 10);
            }
        }

        void DrawRod(Vector2 p, float time)
        {
            NativeArray<Color32> px = lineTex.GetPixelData<Color32>(0);
            for (int i = 0; i < px.Length; i++) px[i] = default;

            Vector2 origin = new Vector2(Mathf.Round(p.x) - LineTexSize / 2, Mathf.Round(p.y) - LineTexSize / 2);
            Rod(p, pose.Value, out var hand, out var tip);

            Vector2? to = null;
            float sag = 0;
            switch (state)
            {
                case State.Casting: to = bobberPos; sag = lineStyle.sagCasting; break;
                case State.Waiting: to = bobberPos + new Vector2(0, -1); sag = lineStyle.sagWaiting; break;
                case State.Bite:
                case State.Fight: to = hookPos + new Vector2(0, 1); break;
                case State.FishFlying: to = fishPos; break;
            }

            // cần cong về phía dây khi cá giật; cá càng khoẻ so với cần thì cong càng gắt
            Vector2 bend = Vector2.zero;
            if (to.HasValue && (state == State.Bite || state == State.Fight || state == State.FishFlying))
            {
                Vector2 dir = (to.Value - tip).normalized;
                var ls = lineStyle;
                float amt = state == State.Bite ? ls.bendBite + Mathf.Sin(time * ls.shakeBiteHz) * ls.shakeBite
                          : state == State.Fight ? ls.bendFight + ls.bendFightHard * difficulty + Mathf.Sin(time * ls.shakeFightHz) * (ls.shakeFight + difficulty)
                          : ls.bendFlying;
                bend = dir * amt;
            }
            Vector2 tipB = tip + bend;
            Vector2 ctrl = (hand + tipB) * 0.5f + bend * 0.4f;

            RodColors(Progress.RodTier, out var grip, out var rodC, out var rodHi, out var reel);
            int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector2 q = Bez(hand, ctrl, tipB, t);
                Plot(px, origin, q, t < 0.22f ? grip : t > 0.82f ? rodHi : rodC);
            }
            Vector2 r0 = Bez(hand, ctrl, tipB, 0.14f);
            Plot(px, origin, r0 + new Vector2(0, 1), reel);
            Plot(px, origin, r0 + new Vector2(1, 1), reel);

            if (to.HasValue)
            {
                Vector2 mid = (tipB + to.Value) * 0.5f + new Vector2(0, sag);
                int m = Mathf.Max(10, Mathf.CeilToInt(Vector2.Distance(tipB, to.Value) * 1.4f));
                Color32 lc = lineStyle.lineColor;
                for (int i = 0; i <= m; i++) Plot(px, origin, Bez(tipB, mid, to.Value, i / (float)m), lc);
            }

            lineTex.Apply(false);
            line.transform.position = BeachLayout.ToWorld(origin + new Vector2(LineTexSize / 2, LineTexSize / 2));
            int lineOrder = player.Facing == BeachArt.Facing.Up ? player.BodyOrder - 1 : player.BodyOrder + 1;
            line.sortingOrder = AboveHull(lineOrder, to ?? bobberPos);
        }

        /// Câu trên thuyền máy: dây / phao đang bay / cá nhấc lên ở PHÍA TRƯỚC người (về phía người xem) phải vẽ đè lên
        /// mạn thuyền gần – nếu không sẽ bị thân thuyền che mất. at = điểm cuối (phao); null = luôn đè (cá trong tay).
        int AboveHull(int order, Vector2? at)
        {
            var b = Boat.Instance;
            if (b == null || !b.InBoat || !b.Type.Motor) return order;
            if (at.HasValue && at.Value.y < player.MapPos.y - 2f) return order;        // quăng về mạn phía xa: giữ như cũ
            return Mathf.Max(order, b.FrontOrder + 1 + Mathf.Max(0, order - player.BodyOrder));
        }

        /// Màu cần câu theo cần đang dùng (Progress.RodTier) – lấy từ Rod Database.
        public static void RodColors(int tier, out Color32 grip, out Color32 rod, out Color32 tip, out Color32 reel)
        {
            // màu từng cần nằm trong Rod Database (Systems/Fishing → Rod Database → Rods → Grip / Rod / Tip / Reel)
            var rods = Beach.Data.RodDatabase.Load().rods;
            var e = rods.Count > 0 ? rods[Mathf.Clamp(tier, 0, rods.Count - 1)] : null;
            if (e == null) { grip = rod = tip = reel = new Color32(255, 0, 255, 255); return; }
            grip = e.grip; rod = e.rod; tip = e.tip; reel = e.reel;
        }

        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) =>
            (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;

        static void Plot(NativeArray<Color32> px, Vector2 origin, Vector2 mapP, Color32 col)
        {
            int x = Mathf.RoundToInt(mapP.x - origin.x), y = Mathf.RoundToInt(mapP.y - origin.y);
            if (x < 0 || y < 0 || x >= LineTexSize || y >= LineTexSize) return;
            px[(LineTexSize - 1 - y) * LineTexSize + x] = col;
        }

        void ShowFloat(string text, Color32 col, Vector2 p)
        {
            floatPos = p + new Vector2(0, -27);
            floatAge = 0;
            if (ui != null && ui.floatTip != null)
            {
                ui.floatTip.hold = 1f; ui.floatTip.fade = 0.4f;
                ui.floatTip.Show(text, col, 1f);
                ui.PlaceTip(ui.floatTip, UiKit.MapToScreenPx(cam, floatPos));
                return;
            }
            if (!textCache.TryGetValue(text, out var s))
            {
                s = UiKit.TipSprite(new[] { text }, col);      // ô nền tối: đọc rõ trên cát / nước
                textCache[text] = s;
            }
            floatText.sprite = s;
        }
    }
}
