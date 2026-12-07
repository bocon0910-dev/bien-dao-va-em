using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// <summary>
    /// Điểm vào của màn bãi biển: dựng camera pixel-perfect, ánh sáng đêm, map và nhân vật.
    /// Gắn script này vào một GameObject rỗng trong scene rồi bấm Play.
    /// </summary>
    public class BeachGame : MonoBehaviour
    {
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
        [Tooltip("Prefab GameAudio (Assets/Prefabs/Audio) – thông số trong AudioLibrary. Để trống = tạo tạm bằng code.")]
        [SerializeField] GameAudio audioPrefab;

        [Header("Hiệu năng")]
        [Tooltip("Khung hình / giây. 30 giúp điện thoại mát và đỡ tốn pin hơn nhiều; pixel art gần như không thấy khác.")]
        public int targetFps = 60;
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

        T Sys<T>(string name) where T : MonoBehaviour
        {
            // hệ thống đặt sẵn trong scene (Hierarchy → Systems, chỉnh thông số trong Inspector) thì dùng luôn,
            // không có thì tạo mới. Bản đặt sẵn lưu ở trạng thái tắt để không chạy Update trước khi Build xong.
            var c = FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (c == null) c = new GameObject(name).AddComponent<T>();
            else if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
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
            new GameObject("WebBridge").AddComponent<WebBridge>();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFps;
#if UNITY_WEBGL && !UNITY_EDITOR
            // trình duyệt: để requestAnimationFrame tự canh nhịp (mượt hơn hẳn đặt FPS cứng bằng setTimeout)
            Application.targetFrameRate = -1;
#endif
            WaterSurface.UseGpu = gpuWater;
#if UNITY_EDITOR
            gameObject.AddComponent<EditorFrameLimiter>().fps = targetFps;
#endif
            Screen.orientation = ScreenOrientation.Portrait;

            BeachLayout.ClearColliders();
            Progress.Load();
            Quests.Load();
            Time.timeScale = 1f;            // phòng hờ: luôn chạy đúng tốc độ khi vào cảnh
            Islands.Current = Progress.CurrentIsland;

            // bản đồ dựng sẵn trong scene (World + IslandMap) – mỗi đảo một scene.
            var map = FindAnyObjectByType<IslandMap>();
            if (map != null && map.island != Islands.Current)
            {
                // đang mở scene của đảo khác (vd. Play từ Beach.unity mà save đang ở Đảo Băng) → sang đúng scene
                if (Islands.HasScene(Islands.Current))
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(Islands.SceneOf(Islands.Current));
                    yield break;
                }
                // GIÀN GIÁO TẠM: đảo chưa có scene riêng → bỏ bản đồ + NPC của đảo kia, dựng đảo bằng code
                DestroyImmediate(map.gameObject); map = null;
                foreach (var it in FindObjectsByType<Interactable>())
                    if (it != null) DestroyImmediate(it.gameObject);
            }
            lit = map != null && map.lit != null ? map.lit : MakeMaterial("Universal Render Pipeline/2D/Sprite-Lit-Default");
            unlit = map != null && map.unlit != null ? map.unlit : MakeMaterial("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            world = new GameObject("WorldRuntime").transform;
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
                loading = LoadingScreen.Create(cam, unlit);
                cam.cullingMask = 1 << LoadingScreen.Layer;               // chỉ vẽ màn hình loading
            }
            else if (slice) cam.cullingMask = 0;
            SetupGlobalLight();
            Step(loading, ++step); if (slice) yield return null;
            if (map != null)
            {
                map.Init();                 // vùng chặn + mặt biển + lửa trại của bản đồ trong scene
                if (Islands.IsIce)
                {
                    // tảng băng nổi: đặt sẵn trong scene (World/Sea/IceBergs); scene thiếu thì tạm dựng bằng code
                    var bergs = map.bergs;
                    bool placed = bergs != null && bergs.HasPlaced;
                    if (bergs == null)
                    {
                        bergs = new GameObject("IceBergs").AddComponent<IceBergs>();
                        bergs.transform.SetParent(world, false);
                    }
                    bergs.Build(lit);
                    if (!placed) mb.SeaRocks(bergs);
                }
                else if (!map.HasSeaRocks) mb.SeaRocks(null);    // scene cũ chưa đặt đá ngầm: tạm dựng bằng code
            }
            else
            {
                BeachLayout.ResetSeaRocks();
                var water = mb.Ground();
                water.Build(lit, unlit);
                IceBergs bergs = null;
                if (Islands.IsIce)
                {
                    bergs = new GameObject("IceBergs").AddComponent<IceBergs>();
                    bergs.transform.SetParent(world, false);
                    bergs.Build(lit);
                }
                mb.SeaRocks(bergs);
                if (Islands.IsIce) mb.GlacierWalls();
            }
            Step(loading, ++step); if (slice) yield return null;
            if (map == null)
            {
                mb.Dock();
                var fx = mb.Camp(fireColor, fireIntensity, out var fireLight);
                fx.Build(lit, unlit, fireLight);
            }
            Step(loading, ++step); if (slice) yield return null;
            if (map == null) { if (Islands.IsIce) mb.NatureIce(); else mb.NatureCoconut(); }
            Step(loading, ++step); if (slice) yield return null;

            // người chơi: prefab đặt sẵn trong scene (chỗ đặt = chỗ đứng khi mở game); vừa đi phà tới: đứng ở bến chỗ thuyền trưởng
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null) { Debug.LogError("[BienDao] Scene chưa có Player – bấm BienDao/Dựng lại (đã chạy)/Tạo prefab nhân vật."); yield break; }
            if (slice) player.enabled = false;
            systems.Add(player);
            player.Init(Islands.Arriving ? BeachLayout.FerryArrival : BeachLayout.ToMap(player.transform.position));

            var fishing = Sys<Beach.Fishing.FishingController>("Fishing");
            fishing.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;

            var shop = Sys<Beach.UI.ShopUI>("Shop");
            shop.Build(player, cam, lit, unlit);
            var upgrade = Sys<Beach.UI.UpgradeUI>("Upgrade");
            upgrade.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;

            // thuyền ra khơi (neo ở đầu bến nhỏ bên trái) + cảnh vật ngoài khơi
            var boat = Sys<Boat>("Boat");
            boat.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            var boatShop = Sys<Beach.UI.BoatShopUI>("BoatShop");
            boatShop.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // lão thuyền trưởng + tàu phá băng ở cuối bến chính (tuyến Đảo Băng)
            var ferry = Sys<Beach.UI.FerryUI>("Ferry");
            ferry.Build(player, cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            var sharks = Sys<Sharks>("Sharks");
            sharks.Build(cam, lit, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // săn cá mập: lao móc tự ném + xác kéo theo thuyền
            var tow = Sys<Tow>("Tow");
            tow.Build(lit);
            var harpoon = Sys<Harpoon>("Harpoon");
            harpoon.Build(player, lit);
            var seaHud = Sys<SeaHud>("SeaHud");
            seaHud.Build(cam, unlit);
            var confirm = Sys<Beach.UI.ConfirmDialog>("ConfirmDialog");
            confirm.Build(player, cam, unlit);
            var sea = Sys<SeaLife>("SeaLife");
            sea.Build(cam, lit, unlit);
            if (!Islands.IsIce)
            {
                // kỳ quan Đảo Dừa: bộ xương Mosasaurus (dựng dần qua nhiều khung hình lúc loading) + xác tàu / xoáy nước
                var wonders = Sys<SeaWonders>("SeaWonders");
                wonders.Build(cam, lit, unlit);
                // đảo hải đăng cuối Vực thẳm + Lão Khải (trước TapMove để chạm NPC / thuyền đang đậu tự đi tới)
                var lighthouse = Sys<Lighthouse>("Lighthouse");
                lighthouse.Build(player, cam, lit, unlit);
                var bones = wonders.BuildSkeleton(lit);
                int n = 0;
                while (bones.MoveNext()) if (slice && (++n % 4) == 0) yield return null;
            }
            Step(loading, ++step); if (slice) yield return null;
            var inventory = Sys<Beach.UI.InventoryUI>("InventoryUI");
            inventory.Build(player, cam, unlit);
            var album = Sys<Beach.UI.AlbumUI>("AlbumUI");
            album.Build(player, cam, unlit);
            Step(loading, ++step); if (slice) yield return null;
            // thủy cung ngoài đảo (khu đất / toà nhà) – trước TapMove để chạm vào là tự đi tới
            var aquariumSite = Sys<AquariumSite>("AquariumSite");
            aquariumSite.Build(player, cam, lit, unlit);
            // điều khiển bằng chạm: chạm / giữ để đi, chạm NPC để tự đi tới mở, nút "Về bờ" khi lái thuyền
            var tapMove = Sys<Beach.UI.TapMove>("TapMove");
            tapMove.Build(cam, player, lit, unlit);
            // cài đặt (góc trên phải, đối xứng ô tiền): chọn chạm để đi / joystick
            var settings = Sys<Beach.UI.SettingsUI>("Settings");
            settings.Build(player, cam, unlit);
            var joystick = Sys<Beach.UI.VirtualJoystick>("Joystick");
            joystick.Build(cam, unlit);
            // nhiệm vụ + hướng dẫn: thẻ góc trái, mũi tên chỉ đường, bàn tay chỉ nút, hộp thoại thuyền trưởng
            var quests = Sys<Beach.UI.QuestUI>("Quests");
            quests.Build(player, cam, unlit);
            // thành tựu (nút cúp trên balo) + kim cương (dưới ô xu)
            var achievements = Sys<Beach.UI.AchievementUI>("Achievements");
            achievements.Build(player, cam, unlit);
            // bên trong thủy cung (bể cá, sàn gỗ, nút chỉnh sửa ở chỗ nút "Về bờ")
            var aquariumUi = Sys<Beach.UI.AquariumUI>("AquariumUI");
            aquariumUi.Build(player, cam, unlit);
            // thủy cung đã xây: dựng sẵn hình bên trong ngay lúc loading (chia nhỏ theo khung hình) – bước vào không bị khựng
            if (Progress.AquariumBuilt(Progress.CurrentIsland))
            {
                var art = aquariumUi.PrebuildArt();
                while (art.MoveNext()) if (slice) yield return null;
            }

            // CameraFollow đặt sẵn trên Main Camera (chỉnh độ mượt trong Inspector); scene cũ chưa có thì thêm
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.SnapToTarget();
            if (Islands.IsIce)
            {
                // tuyết rơi: 2 lớp ảnh lặp (2 vật thể) – đặt sẵn trong scene thì dùng, chưa có thì tạo
                var snow = FindAnyObjectByType<SnowFx>();
                if (snow == null) snow = new GameObject("Snowfall").AddComponent<SnowFx>();
                snow.Build(cam, unlit);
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

        static Material MakeMaterial(string shaderName)
        {
            var sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogWarning($"[Beach] Không tìm thấy shader {shaderName}, dùng Sprites/Default.");
                sh = Shader.Find("Sprites/Default");
            }
            return new Material(sh);
        }

        // ------------------------------------------------------------------
        Camera SetupCamera()
        {
            // Camera, Pixel Perfect Camera, CameraFollow, Vignette: đặt sẵn trong scene (menu BienDao/Dựng lại (đã chạy)/Camera + ánh sáng + viền tối),
            // chỉnh trong Inspector. Code chỉ đặt cỡ vùng nhìn (đổi theo màn hình máy) – và tự dựng khi scene cũ còn thiếu.
            var cam = Camera.main;
            var ppc = cam != null ? cam.GetComponent<PixelPerfectCamera>() : null;
            if (cam == null || ppc == null)
            {
                // GIÀN GIÁO TẠM: scene chưa có camera chuẩn → dựng như cũ
                if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(6, 9, 20, 255);
                cam.transform.position = new Vector3(0, 0, -10);
                ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
                ppc.assetsPPU = BeachLayout.PPU;
                ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
                ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;      // chỉ có thanh mỏng khi máy vượt giới hạn rộng / cao
            }
            BeachLayout.FitView(Screen.width, Screen.height);
            ppc.refResolutionX = BeachLayout.RefW;
            ppc.refResolutionY = BeachLayout.ViewH;

            if (cam.GetComponentInChildren<VignetteFit>(true) == null)
            {
                // GIÀN GIÁO TẠM: chưa có Vignette trong scene → vẽ bằng code, bám camera
                var v = Place("Vignette", BeachArt.Vignette(BeachLayout.RefW, 440), Vector2.zero, BeachLayout.OrderVignette, true);
                v.transform.SetParent(cam.transform, false);
                v.transform.localPosition = new Vector3(0, 0, 10);
                v.AddComponent<VignetteFit>();
            }
            return cam;
        }

        void SetupGlobalLight()
        {
            Light2D global = null;
            foreach (var l in FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
                if (l.lightType == Light2D.LightType.Global) { global = l; break; }
            if (global == null)
            {
                global = new GameObject("Global Light 2D").AddComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
            }
            global.color = Islands.IsIce ? iceAmbientColor : ambientColor;
            global.intensity = Islands.IsIce ? iceAmbientIntensity : ambientIntensity;
            globalLight = global;
        }

        // ------------------------------------------------------------------
        GameObject Place(string n, Sprite s, Vector2 mapPos, int order, bool emissive = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(world, false);
            go.transform.position = BeachLayout.ToWorld(mapPos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = emissive ? unlit : lit;
            sr.sortingOrder = order;
            return go;
        }
    }
}
