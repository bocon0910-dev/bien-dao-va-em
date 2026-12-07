using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// <summary>
    /// Điểm vào của màn bãi biển: dựng camera pixel-perfect, ánh sáng đêm, map và nhân vật.
    /// Gắn script này vào một GameObject rỗng trong scene rồi bấm Play.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class BeachGame : MonoBehaviour
    {
        // ======== NỐI TRỰC TIẾP (kéo object trong Hierarchy vào). Không ô nào được tự tìm / tự tạo bằng code. ========
        [Header("Cảnh của đảo này")]
        [Tooltip("World (component IslandMap) – bản đồ của đảo trong scene này.")]
        [SerializeField] IslandMap map;
        [Tooltip("Nhân vật (prefab Player đặt trong scene). Chỗ đặt = chỗ đứng khi mở game.")]
        [SerializeField] PlayerController player;
        [Tooltip("Main Camera (có Pixel Perfect Camera + CameraFollow + Vignette con).")]
        [SerializeField] Camera mainCamera;
        [Tooltip("Global Light 2D – ánh sáng đêm chung (màu chỉnh ở mục Ánh sáng đêm bên dưới).")]
        [SerializeField] Light2D globalLight2D;
        [Tooltip("Tuyết rơi (chỉ Đảo Băng). Đảo Dừa để trống.")]
        [SerializeField] SnowFx snow;

        [Header("Hệ thống (các object con của Systems)")]
        [SerializeField] Beach.Fishing.FishingController fishing;
        [SerializeField] Beach.UI.ShopUI shop;
        [SerializeField] Beach.UI.UpgradeUI upgrade;
        [SerializeField] Boat boat;
        [SerializeField] Beach.UI.BoatShopUI boatShop;
        [SerializeField] Beach.UI.FerryUI ferry;
        [SerializeField] Sharks sharks;
        [SerializeField] Tow tow;
        [SerializeField] Harpoon harpoon;
        [SerializeField] SeaHud seaHud;
        [SerializeField] Beach.UI.ConfirmDialog confirmDialog;
        [SerializeField] SeaLife seaLife;
        [Tooltip("Chỉ Đảo Dừa (bộ xương Mosasaurus, xác tàu, xoáy nước).")]
        [SerializeField] SeaWonders seaWonders;
        [Tooltip("Chỉ Đảo Dừa (đảo hải đăng + Lão Khải).")]
        [SerializeField] Lighthouse lighthouse;
        [SerializeField] Beach.UI.InventoryUI inventory;
        [SerializeField] Beach.UI.AlbumUI album;
        [SerializeField] AquariumSite aquariumSite;
        [SerializeField] Beach.UI.TapMove tapMove;
        [SerializeField] Beach.UI.SettingsUI settings;
        [SerializeField] Beach.UI.VirtualJoystick joystick;
        [SerializeField] Beach.UI.QuestUI quests;
        [SerializeField] Beach.UI.AchievementUI achievements;
        [SerializeField] Beach.UI.AquariumUI aquariumUi;

        [Header("Giao diện + trang web")]
        [Tooltip("Object con tên đúng \"WebBridge\" (trang web gửi tin \"Continue\" tới object có tên này).")]
        [SerializeField] WebBridge webBridge;
        [Tooltip("LoadingCanvas → LoadingView (màn hình loading trong Unity / app).")]
        [SerializeField] Beach.UI.LoadingView loadingView;
        [Tooltip("UI/View/Dialog (DialogView) – giữ ô Portraits.")]
        [SerializeField] Beach.UI.DialogView dialogView;

        /// BeachGame của scene đang chạy (tự ghi lúc Awake – không phải tìm kiếm).
        public static BeachGame Current { get; private set; }
        /// Camera chính (ô Main Camera).
        public Camera MainCamera => mainCamera;

        /// Hệ thống kiểu T đang nối vào các ô trên (null = ô trống). Các file dữ liệu đọc ô của hệ thống qua đây.
        public T SystemOf<T>() where T : Object
        {
            foreach (var o in Slots()) if (o is T t) return t;
            return null;
        }

        System.Collections.Generic.IEnumerable<Object> Slots()
        {
            yield return map; yield return player; yield return mainCamera; yield return globalLight2D; yield return snow;
            yield return fishing; yield return shop; yield return upgrade; yield return boat; yield return boatShop; yield return ferry;
            yield return sharks; yield return tow; yield return harpoon; yield return seaHud; yield return confirmDialog; yield return seaLife;
            yield return seaWonders; yield return lighthouse; yield return inventory; yield return album; yield return aquariumSite;
            yield return tapMove; yield return settings; yield return joystick; yield return quests; yield return achievements;
            yield return aquariumUi; yield return dialogView;
        }

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; }

        /// Ô bắt buộc còn trống → liệt kê hết một lần, dừng dựng cảnh.
        bool CheckSlots()
        {
            var miss = new System.Collections.Generic.List<string>();
            void Need(Object o, string n) { if (o == null) miss.Add(n); }
            Need(map, "Map"); Need(player, "Player"); Need(mainCamera, "Main Camera"); Need(globalLight2D, "Global Light 2D");
            // Snow không chặn: thiếu thì chỉ báo lỗi lúc dựng tuyết (đảo vẫn chơi được)
            Need(fishing, "Fishing"); Need(shop, "Shop"); Need(upgrade, "Upgrade"); Need(boat, "Boat"); Need(boatShop, "Boat Shop");
            Need(ferry, "Ferry"); Need(sharks, "Sharks"); Need(tow, "Tow"); Need(harpoon, "Harpoon"); Need(seaHud, "Sea Hud");
            Need(confirmDialog, "Confirm Dialog"); Need(seaLife, "Sea Life");
            if (!Islands.IsIce) { Need(seaWonders, "Sea Wonders"); Need(lighthouse, "Lighthouse"); }
            Need(inventory, "Inventory"); Need(album, "Album"); Need(aquariumSite, "Aquarium Site"); Need(tapMove, "Tap Move");
            Need(settings, "Settings"); Need(joystick, "Joystick"); Need(quests, "Quests"); Need(achievements, "Achievements");
            Need(aquariumUi, "Aquarium Ui"); Need(dialogView, "Dialog View");
            if (miss.Count == 0) return true;
            Debug.LogError("[Beach] BeachGame còn " + miss.Count + " ô trống: " + string.Join(", ", miss) +
                           ". Kéo object tương ứng trong Hierarchy vào, hoặc chạy BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống.", this);
            return false;
        }

        [Header("Ánh sáng đêm")]
        [Tooltip("Màu ánh sáng chung (Global Light 2D) ở Đảo Dừa.")]
        public Color ambientColor = new Color(0.34f, 0.40f, 0.68f);
        public float ambientIntensity = 0.9f;
        [Tooltip("Màu ánh sáng chung ở Đảo Băng (lạnh, sáng hơn vì tuyết hắt sáng).")]
        public Color iceAmbientColor = new Color(0.40f, 0.50f, 0.80f);
        public float iceAmbientIntensity = 0.95f;
        public Color fireColor = new Color(1f, 0.56f, 0.26f);
        public float fireIntensity = 1.35f;

        [Header("Âm thanh")]
        [Tooltip("Prefab GameAudio (Assets/Prefabs/Audio) – thông số trong AudioLibrary. Bắt buộc.")]
        [SerializeField] GameAudio audioPrefab;

        [Header("Hiệu năng")]
        [Tooltip("Khung hình / giây. 30 giúp điện thoại mát và đỡ tốn pin hơn nhiều; pixel art gần như không thấy khác.")]
        public int targetFps = 60;
        [Tooltip("Chỉ trong Editor: khoá FPS lúc Play (máy đỡ nóng) và ghi FPS từng phần vào Temp/beach_perf.txt. Bản build không có.")]
        public bool editorFrameLimit = true;
        [Tooltip("Vẽ mặt biển bằng shader trên GPU (nhanh). Tắt để quay về vẽ bằng CPU.")]
        public bool gpuWater = true;

        [Header("Màn hình loading")]
        [Tooltip("Hiện màn hình loading (người câu cá kéo lên con cá lớn → Bấm để tiếp tục) khi vào game trong Unity / app. " +
                 "Bản web luôn dùng màn hình loading của trang web. Bỏ tick để test nhanh trong Editor.")]
        public bool showLoading = true;

        Material lit, unlit;
        Light2D globalLight;
        Transform world;

        /// Người chơi đã bấm "Bấm để tiếp tục" ở màn hình loading (bản web: của trang web; Unity / app: LoadingScreen).
        /// Tắt màn hình loading (showLoading) thì luôn true.
        /// Lời chào của thuyền trưởng chờ cờ này. Giữ nguyên qua các lần tải lại cảnh (đi đảo).
        public static bool Continued { get; private set; }
        public static void MarkContinued() => Continued = true;

        // Có màn hình loading (web / Unity): dựng cảnh chia làm nhiều khung hình (trình duyệt không bị khoá cứng mấy giây,
        // hoạt ảnh loading vẫn chạy); các hệ thống tạm tắt Update tới khi dựng xong (Unity: tới khi bấm tiếp tục).
        bool slice;
        readonly System.Collections.Generic.List<Behaviour> systems = new System.Collections.Generic.List<Behaviour>();

        /// Bật hệ thống đã nối ở ô (đặt sẵn trong scene ở trạng thái tắt để không chạy Update trước khi dựng xong).
        T Sys<T>(T c) where T : MonoBehaviour
        {
            if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
            c.enabled = !slice;
            systems.Add(c);
            return c;
        }

        /// Đảo đã dựng xong, màn loading đã đóng → giao diện Canvas mới được hiện (UiCanvas đọc cờ này).
        public static bool UiReady { get; private set; }

        System.Collections.IEnumerator Start()
        {
            UiReady = false;
            GameAudio.Ensure(audioPrefab);     // nhạc + âm thanh (sống xuyên các lần chuyển đảo)
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            bool unityLoading = !web && showLoading && !Islands.Arriving;     // đi đảo: không chiếu lại cảnh câu cá
            slice = web || unityLoading;
            if (unityLoading) Continued = false;
            else if (!web) Continued = true;
            if (webBridge == null || webBridge.name != "WebBridge") AssetLink.Missing("BeachGame → Web Bridge (object con tên đúng \"WebBridge\" – trang web gọi theo tên này)");
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFps;
#if UNITY_WEBGL && !UNITY_EDITOR
            // trình duyệt: để requestAnimationFrame tự canh nhịp (mượt hơn hẳn đặt FPS cứng bằng setTimeout)
            Application.targetFrameRate = -1;
#endif
            WaterSurface.UseGpu = gpuWater;
#if UNITY_EDITOR
            if (editorFrameLimit) gameObject.AddComponent<EditorFrameLimiter>().fps = targetFps;
#endif
            Screen.orientation = ScreenOrientation.Portrait;

            BeachLayout.ClearColliders();
            Progress.Load();
            Quests.Load();
            Time.timeScale = 1f;            // phòng hờ: luôn chạy đúng tốc độ khi vào cảnh
            Islands.Current = Progress.CurrentIsland;

            // bản đồ của đảo trong scene này (ô Map). Đang mở scene của đảo khác (vd. Play từ Beach.unity mà save ở Đảo Băng) → sang đúng scene.
            if (map != null && map.island != Islands.Current)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(Islands.SceneOf(Islands.Current));
                yield break;
            }
            if (!CheckSlots()) yield break;
            if (map.sea != null) map.sea.Apply();      // vùng biển của đúng đảo này (SeaArea)
            else AssetLink.Missing("World → IslandMap → Sea (chạy BienDao/Đưa vào scene/Vùng biển)");
            if (map.lit == null || map.unlit == null) { AssetLink.Missing("World → IslandMap → Lit / Unlit (material)"); yield break; }
            lit = map.lit;
            unlit = map.unlit;
            world = new GameObject("WorldRuntime").transform;     // chỗ chứa vật sinh ra lúc chơi (cá mập, lao, xác…)
            var mb = new MapBuild { root = world, lit = lit, unlit = unlit };

            // gộp mọi sprite dựng trong lúc khởi tạo vào vài tấm atlas → ít draw call
            Beach.Pixel.SpriteAtlas.Begin();
            var cam = SetupCamera();
            // đang dựng dở (bản web, chia nhiều khung hình): camera chỉ tô nền tối – không lộ cảnh dựng nửa chừng (lúc đi đảo)
            int camMask = cam.cullingMask;
            LoadingScreen loading = null;
            int step = 0;
            if (unityLoading)
            {
                loading = LoadingScreen.Create(cam, unlit, loadingView);
                cam.cullingMask = 1 << LoadingScreen.Layer;               // chỉ vẽ màn hình loading
            }
            else if (slice) cam.cullingMask = 0;
            SetupGlobalLight();
            Step(loading, ++step); if (slice) yield return null;
            map.Init();                 // vùng chặn + mặt biển + lửa trại của bản đồ trong scene
            if (Islands.IsIce)
            {
                // tảng băng nổi: đặt sẵn trong scene (World/Sea/IceBergs)
                var bergs = map.bergs;
                if (bergs == null) AssetLink.Missing("World → IslandMap → Bergs (World/Sea/IceBergs)");
                else
                {
                    bool placed = bergs.HasPlaced;
                    bergs.Build(lit);
                    if (!placed) mb.SeaRocks(bergs);
                }
            }
            else if (!map.HasSeaRocks) mb.SeaRocks(null);    // scene cũ chưa đặt đá ngầm: tạm dựng bằng code (bước 6 bỏ)
            Step(loading, ++step); if (slice) yield return null;
            Step(loading, ++step); if (slice) yield return null;
            Step(loading, ++step); if (slice) yield return null;

            // người chơi: prefab đặt sẵn trong scene (chỗ đặt = chỗ đứng khi mở game); vừa đi phà tới: đứng ở bến chỗ thuyền trưởng
            if (slice) player.enabled = false;
            systems.Add(player);
            player.Init(Islands.Arriving ? BeachLayout.FerryArrival : BeachLayout.ToMap(player.transform.position));

            Sys(fishing);
            fishing.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;

            Sys(shop);
            shop.Build(player, cam, lit, unlit);
            Sys(upgrade);
            upgrade.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;

            // thuyền ra khơi (neo ở đầu bến nhỏ bên trái) + cảnh vật ngoài khơi
            Sys(boat);
            boat.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            Sys(boatShop);
            boatShop.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // lão thuyền trưởng + tàu phá băng ở cuối bến chính (tuyến Đảo Băng)
            Sys(ferry);
            ferry.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            Sys(sharks);
            sharks.Build(cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // săn cá mập: lao móc tự ném + xác kéo theo thuyền
            Sys(tow);
            tow.Build(lit);
            Sys(harpoon);
            harpoon.Build(player, lit);
            Sys(seaHud);
            seaHud.Build(cam, unlit);
            Sys(confirmDialog);
            confirmDialog.Build(player, cam, unlit);
            Sys(seaLife);
            seaLife.Build(cam, lit, unlit);
            if (!Islands.IsIce)
            {
                // kỳ quan Đảo Dừa: bộ xương Mosasaurus (dựng dần qua nhiều khung hình lúc loading) + xác tàu / xoáy nước
                Sys(seaWonders);
                seaWonders.Build(cam, lit, unlit);
                // đảo hải đăng cuối Vực thẳm + Lão Khải (trước TapMove để chạm NPC / thuyền đang đậu tự đi tới)
                Sys(lighthouse);
                lighthouse.Build(player, cam, lit, unlit);
                var bones = seaWonders.BuildSkeleton(lit);
                int n = 0;
                while (bones.MoveNext()) if (slice && (++n % 4) == 0) yield return null;
            }
            Step(loading, ++step); if (slice) yield return null;
            Sys(inventory);
            inventory.Build(player, cam, unlit);
            Sys(album);
            album.Build(player, cam, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // thủy cung ngoài đảo (khu đất / toà nhà) – trước TapMove để chạm vào là tự đi tới
            Sys(aquariumSite);
            aquariumSite.Build(player, cam, lit, unlit);
            // điều khiển bằng chạm: chạm / giữ để đi, chạm NPC để tự đi tới mở, nút "Về bờ" khi lái thuyền
            Sys(tapMove);
            tapMove.Build(cam, player, lit, unlit);
            // cài đặt (góc trên phải, đối xứng ô tiền): chọn chạm để đi / joystick
            Sys(settings);
            settings.Build(player, cam, unlit);
            Sys(joystick);
            joystick.Build(cam, unlit);
            // nhiệm vụ + hướng dẫn: thẻ góc trái, mũi tên chỉ đường, bàn tay chỉ nút, hộp thoại thuyền trưởng
            Sys(quests);
            quests.Build(player, cam, unlit);
            // thành tựu (nút cúp trên balo) + kim cương (dưới ô xu)
            Sys(achievements);
            achievements.Build(player, cam, unlit);
            // bên trong thủy cung (bể cá, sàn gỗ, nút chỉnh sửa ở chỗ nút "Về bờ")
            Sys(aquariumUi);
            aquariumUi.Build(player, cam, unlit);
            // thủy cung đã xây: dựng sẵn hình bên trong ngay lúc loading (chia nhỏ theo khung hình) – bước vào không bị khựng
            if (Progress.AquariumBuilt(Progress.CurrentIsland))
            {
                var art = aquariumUi.PrebuildArt();
                while (art.MoveNext()) if (slice) yield return null;
            }

            // CameraFollow đặt sẵn trên Main Camera (chỉnh độ mượt trong Inspector)
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) AssetLink.Missing("Main Camera → component CameraFollow");
            else { follow.target = player.transform; follow.SnapToTarget(); }
            if (Islands.IsIce)
            {
                // tuyết rơi: object đặt sẵn trong scene (ô Snow)
                if (snow == null) AssetLink.Missing("BeachGame → Snow (tuyết Đảo Băng)");
                else snow.Build(cam, unlit);
            }
            Step(loading, ++step); if (slice) yield return null;
            Beach.Pixel.SpriteAtlas.End();
            Islands.Arrived();

            // Unity / app: màn hình loading cho nhân vật kéo cá lên rồi chờ người chơi bấm "Bấm để tiếp tục"
            if (loading != null)
            {
                loading.BuildFinished();
                while (loading != null && !loading.Continued) yield return null;
                MarkContinued();
            }
            foreach (var s in systems) if (s != null) s.enabled = true;
            UiReady = true;
            cam.cullingMask = camMask;              // màn hình loading đang mờ dần: lộ dần đảo phía sau

            // bản web: chờ vài khung hình cho cảnh vẽ xong hẳn rồi báo trang web tắt màn hình loading
            if (web)
            {
                for (int i = 0; i < 3; i++) yield return null;
                WebBridge.NotifyReady();
            }
        }

        /// Thanh tải của màn hình loading (Unity): bước thứ step / 13 bước dựng đảo.
        static void Step(LoadingScreen loading, int step)
        {
            if (loading != null) loading.SetProgress(step / 13f);
        }

        // ------------------------------------------------------------------
        Camera SetupCamera()
        {
            // Camera, Pixel Perfect Camera, CameraFollow, Vignette: đặt sẵn trong scene, chỉnh trong Inspector.
            // Code chỉ đặt cỡ vùng nhìn (đổi theo màn hình máy).
            var cam = mainCamera;
            var ppc = cam.GetComponent<PixelPerfectCamera>();
            BeachLayout.FitView(Screen.width, Screen.height);
            if (ppc == null) AssetLink.Missing("Main Camera → component Pixel Perfect Camera");
            else { ppc.refResolutionX = BeachLayout.RefW; ppc.refResolutionY = BeachLayout.ViewH; }
            return cam;
        }

        void SetupGlobalLight()
        {
            globalLight = globalLight2D;
            globalLight.color = Islands.IsIce ? iceAmbientColor : ambientColor;
            globalLight.intensity = Islands.IsIce ? iceAmbientIntensity : ambientIntensity;
        }

    }
}
