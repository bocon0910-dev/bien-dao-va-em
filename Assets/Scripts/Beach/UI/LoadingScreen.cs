using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using Beach.UI;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Màn hình loading chạy trong Unity (Editor, app Android / iOS) – giống hệt bản web (template BienDaoMobile):
    /// người câu cá ở đầu bến + thanh tải theo từng bước dựng đảo → dựng xong và đã ≥ MinSeconds giây: cá cắn,
    /// giật cần, giơ một con cá lớn ngẫu nhiên → "Bấm để tiếp tục" → mờ dần rồi tự huỷ.
    /// Vẽ trên camera, lớp (layer) riêng: lúc đang dựng, camera chỉ vẽ lớp này (BeachGame đặt cullingMask).
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        /// Lớp "UI" có sẵn của Unity – không vật thể nào khác của game dùng.
        public const int Layer = 5;
        const int Order = 5000;
        const float MinSeconds = 5f, FadeSeconds = 0.35f;

        enum Phase { Loading, Bite, Pull, Lift, Tap, Fade, Done }

        Camera cam;
        SpriteRenderer bg, scene, title, hint, label, tap, barBack, barFill;
        Sprite[] idle, bite, pull, lift;
        /// Màn loading dựng sẵn trong scene (Canvas "LoadingCanvas"); null = vẽ bằng code như cũ (scene chưa chạy menu 9. Màn loading).
        LoadingView view;
        float minSeconds = MinSeconds, fadeSeconds = FadeSeconds;
        Phase phase = Phase.Loading;
        float t, phaseT, progress;
        bool built;
        const int BarW = 80;

        /// Đã bấm "Bấm để tiếp tục" (đang mờ dần hoặc đã xong) – BeachGame bật game lên từ lúc này.
        public bool Continued => phase == Phase.Fade || phase == Phase.Done;

        public static LoadingScreen Create(Camera cam, Material unlit, LoadingView view)
        {
            var go = new GameObject("LoadingScreen");
            go.layer = Layer;
            var ls = go.AddComponent<LoadingScreen>();
            ls.view = view;
            ls.Build(cam, unlit);
            return ls;
        }

        SpriteRenderer Sr(string n, Material m, int order)
        {
            var sr = UiKit.NewSr(n, cam.transform, m, Order + order);
            sr.gameObject.layer = Layer;
            sr.enabled = true;
            return sr;
        }

        /// Không vào atlas (atlas chỉ xong lúc dựng xong). Pivot luôn là số nguyên (chia nguyên): neo đúng ô pixel, chữ không nhoè.
        static Sprite Own(PixelCanvas c, int px, int py) => c.ToSpriteOwn(px, py);

        /// Xong loading: trả bộ nhớ texture riêng của mọi sprite đã tạo (mỗi sprite đúng một lần).
        void FreeAll()
        {
            var all = new System.Collections.Generic.HashSet<Sprite>();
            foreach (var sr in new[] { bg, scene, title, hint, label, tap, barBack, barFill }) if (sr != null && sr.sprite != null) all.Add(sr.sprite);
            foreach (var set in new[] { idle, bite, pull, lift }) if (set != null) foreach (var s in set) if (s != null) all.Add(s);
            foreach (var s in all)
            {
                if (s.texture != null) Destroy(s.texture);
                Destroy(s);
            }
        }

        void Build(Camera camera, Material unlit)
        {
            cam = camera;
            if (view == null) AssetLink.Missing("BeachGame → Loading View (LoadingCanvas trong scene)");
            if (view != null && view.Begin())
            {
                minSeconds = view.minSeconds; fadeSeconds = view.fadeSeconds;
                return;
            }
            if (view != null) { view.End(); view = null; }      // chưa có hình PNG → vẽ cách cũ
            // nền tối phủ kín
            var dc = new PixelCanvas(4, 4);
            dc.Rect(0, 0, 4, 4, C(6, 9, 20));
            bg = Sr("LoadingBg", unlit, 0);
            bg.sprite = Own(dc, 2, 2);
            bg.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 4, 160, 1);
            bg.transform.localPosition = new Vector3(0, 0, 10);

            // khung cảnh: chọn sẵn một con cá lớn ngẫu nhiên
            LoadingArt.Prepare();
            int fi = Random.Range(0, LoadingArt.BigFish.Length);
            var fishArt = LoadingArt.BigFishArt(fi, out string fishLabel);
            idle = new Sprite[LoadingArt.IdleFrames];
            for (int i = 0; i < idle.Length; i++) idle[i] = Own(LoadingArt.Idle(i), LoadingArt.W / 2, LoadingArt.H / 2);
            bite = new Sprite[LoadingArt.BiteFrames];
            for (int i = 0; i < bite.Length; i++) bite[i] = Own(LoadingArt.Bite(i), LoadingArt.W / 2, LoadingArt.H / 2);
            pull = new Sprite[LoadingArt.PullFrames];
            for (int i = 0; i < pull.Length; i++) pull[i] = Own(LoadingArt.Pull(i), LoadingArt.W / 2, LoadingArt.H / 2);
            lift = new Sprite[LoadingArt.LiftFrames];
            for (int i = 0; i < lift.Length; i++) lift[i] = Own(LoadingArt.Lift(i, fishArt), LoadingArt.W / 2, LoadingArt.H / 2);
            scene = Sr("LoadingScene", unlit, 1);
            scene.sprite = idle[0];

            title = Sr("LoadingTitle", unlit, 2);
            var tc = LoadingArt.Text("Biển Đảo & Em", C(255, 214, 80));
            title.sprite = Own(tc, tc.W / 2, tc.H / 2);

            var hc = LoadingArt.Text("Đang dựng đảo...", C(150, 164, 200));
            hint = Sr("LoadingHint", unlit, 2);
            hint.sprite = Own(hc, hc.W / 2, hc.H / 2);

            var lc = LoadingArt.Text(fishLabel, C(255, 214, 80));
            label = Sr("LoadingFish", unlit, 2);
            label.sprite = Own(lc, lc.W / 2, lc.H / 2);

            var pc = LoadingArt.Text("Bấm để tiếp tục", C(255, 252, 244));
            tap = Sr("LoadingTap", unlit, 2);
            tap.sprite = Own(pc, pc.W / 2, pc.H / 2);

            // thanh tải: khung + ruột vàng (ruột 1 px kéo giãn theo tiến độ)
            var bc = new PixelCanvas(BarW + 4, 7);
            bc.Rect(1, 0, BarW + 2, 7, C(78, 108, 168));
            bc.Rect(0, 1, BarW + 4, 5, C(78, 108, 168));
            bc.Rect(2, 2, BarW, 3, C(20, 26, 51));
            barBack = Sr("LoadingBar", unlit, 2);
            barBack.sprite = Own(bc, bc.W / 2, bc.H / 2);
            var fc = new PixelCanvas(1, 3);
            fc.Rect(0, 0, 1, 3, C(255, 214, 80));
            barFill = Sr("LoadingBarFill", unlit, 3);
            barFill.sprite = Own(fc, 0, 1);

            ShowRows();
            Layout();
        }

        /// Tiến độ dựng đảo 0..1 (thanh tải).
        public void SetProgress(float p) { progress = Mathf.Clamp01(p); if (view != null) view.SetProgress(progress); }

        /// BeachGame dựng xong: đủ MinSeconds giây thì bắt đầu cảnh kéo cá.
        public void BuildFinished() { built = true; progress = 1f; if (view != null) view.SetProgress(1f); }

        void SetPhase(Phase p) { phase = p; phaseT = 0f; ShowRows(); }

        /// Mỗi bước chỉ hiện đúng các dòng chữ của bước đó (không bao giờ chồng nhau).
        void ShowRows()
        {
            if (view != null)
            {
                view.ShowRows(phase == Phase.Loading, phase == Phase.Lift || phase == Phase.Tap || phase == Phase.Fade, phase == Phase.Tap || phase == Phase.Fade);
                return;
            }
            bool loading = phase == Phase.Loading;
            barBack.enabled = barFill.enabled = hint.enabled = loading;
            label.enabled = phase == Phase.Lift || phase == Phase.Tap || phase == Phase.Fade;
            tap.enabled = phase == Phase.Tap || phase == Phase.Fade;
        }

        static void Place(SpriteRenderer sr, float x, float y) =>
            sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(y) / BeachLayout.PPU), 10);

        void Layout()
        {
            // px so với tâm màn hình, y hướng xuống
            const float sceneY = -8f;
            Place(scene, 0, sceneY);
            float top = sceneY - LoadingArt.H / 2f, bottom = sceneY + LoadingArt.H / 2f;
            Place(title, 0, top - 12);
            Place(barBack, 0, bottom + 10);
            float fillW = Mathf.Round(BarW * progress);
            barFill.transform.localScale = new Vector3(Mathf.Max(0f, fillW), 1, 1);
            Place(barFill, -BarW / 2f, bottom + 10);
            barFill.enabled = barBack.enabled && fillW > 0;
            Place(hint, 0, bottom + 22);
            Place(label, 0, bottom + 10);
            Place(tap, 0, bottom + 28);
        }

        void UpdateView()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            phaseT += dt;
            switch (phase)
            {
                case Phase.Loading:
                    view.SetFrame(LoadingView.Kind.Idle, Mathf.FloorToInt(t / view.idleFrame));
                    if (built && t >= minSeconds) SetPhase(Phase.Bite);
                    break;
                case Phase.Bite:
                    view.SetFrame(LoadingView.Kind.Bite, Mathf.FloorToInt(phaseT / view.biteFrame));
                    if (phaseT >= view.biteTime) SetPhase(Phase.Pull);
                    break;
                case Phase.Pull:
                    view.SetFrame(LoadingView.Kind.Pull, Mathf.FloorToInt(phaseT / view.pullFrame));
                    if (phaseT >= view.pullTime) SetPhase(Phase.Lift);
                    break;
                case Phase.Lift:
                case Phase.Tap:
                    view.SetFrame(LoadingView.Kind.Lift, Mathf.FloorToInt(t / view.liftFrame));
                    if (phase == Phase.Lift && phaseT >= view.liftTime) SetPhase(Phase.Tap);
                    if (phase == Phase.Tap)
                    {
                        view.SetTapVisible(Mathf.Repeat(phaseT, view.tapBlinkPeriod) < view.tapBlinkOn);     // nhấp nháy
                        var kb = Keyboard.current;
                        bool key = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
                        if (key || FishingController.PointerPressed(out _))
                        {
                            UiKit.Consume();
                            SetPhase(Phase.Fade);
                        }
                    }
                    break;
                case Phase.Fade:
                    view.SetFrame(LoadingView.Kind.Lift, Mathf.FloorToInt(t / view.liftFrame));
                    view.SetAlpha(1f - Mathf.Clamp01(phaseT / fadeSeconds));
                    if (phaseT >= fadeSeconds)
                    {
                        phase = Phase.Done;
                        view.End();
                        Destroy(gameObject);
                    }
                    break;
            }
        }

        void Update()
        {
            if (cam == null) return;
            if (view != null) { UpdateView(); return; }
            float dt = Time.unscaledDeltaTime;
            t += dt;
            phaseT += dt;

            switch (phase)
            {
                case Phase.Loading:
                    scene.sprite = idle[Mathf.FloorToInt(t / 0.32f) % idle.Length];
                    if (built && t >= MinSeconds) SetPhase(Phase.Bite);
                    break;
                case Phase.Bite:
                    scene.sprite = bite[Mathf.FloorToInt(phaseT / 0.12f) % bite.Length];
                    if (phaseT >= 0.9f) SetPhase(Phase.Pull);
                    break;
                case Phase.Pull:
                    scene.sprite = pull[Mathf.FloorToInt(phaseT / 0.15f) % pull.Length];
                    if (phaseT >= 1.3f) SetPhase(Phase.Lift);
                    break;
                case Phase.Lift:
                case Phase.Tap:
                    scene.sprite = lift[Mathf.FloorToInt(t / 0.25f) % lift.Length];
                    if (phase == Phase.Lift && phaseT >= 0.7f) SetPhase(Phase.Tap);
                    if (phase == Phase.Tap)
                    {
                        tap.enabled = Mathf.Repeat(phaseT, 1.1f) < 0.72f;           // nhấp nháy
                        var kb = Keyboard.current;
                        bool key = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
                        if (key || FishingController.PointerPressed(out _))
                        {
                            UiKit.Consume();
                            SetPhase(Phase.Fade);
                        }
                    }
                    break;
                case Phase.Fade:
                {
                    scene.sprite = lift[Mathf.FloorToInt(t / 0.25f) % lift.Length];
                    float a = 1f - Mathf.Clamp01(phaseT / FadeSeconds);
                    var col = new Color(1, 1, 1, a);
                    foreach (var sr in new[] { bg, scene, title, label, tap }) sr.color = col;
                    if (phaseT >= FadeSeconds)
                    {
                        phase = Phase.Done;
                        FreeAll();
                        foreach (var sr in new[] { bg, scene, title, hint, label, tap, barBack, barFill })
                            if (sr != null) Destroy(sr.gameObject);
                        Destroy(gameObject);
                        return;
                    }
                    break;
                }
            }
            Layout();
        }
    }
}
