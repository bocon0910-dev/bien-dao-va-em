using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Màn hình loading chạy trong Unity (Editor, app Android / iOS) – giống hệt bản web (template BienDaoMobile):
    /// người câu cá ở đầu bến + thanh tải theo từng bước dựng đảo → dựng xong và đã ≥ MinSeconds giây: cá cắn,
    /// giật cần, giơ một con cá lớn ngẫu nhiên → "Bấm để tiếp tục" → mờ dần rồi tự huỷ.
    /// Hình + chữ là Canvas "LoadingCanvas" dựng sẵn trong scene (LoadingView + file LoadingArt); lớp (layer) riêng: lúc đang dựng,
    /// camera chỉ vẽ lớp này (BeachGame đặt cullingMask). Thiếu LoadingView / LoadingArt: báo lỗi đỏ, bỏ qua màn loading (không vẽ thay).
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        /// Lớp "UI" có sẵn của Unity – không vật thể nào khác của game dùng.
        public const int Layer = 5;
        const float MinSeconds = 5f, FadeSeconds = 0.35f;

        enum Phase { Loading, Bite, Pull, Lift, Tap, Fade, Done }

        Camera cam;
        /// Màn loading dựng sẵn trong scene (Canvas "LoadingCanvas").
        LoadingView view;
        float minSeconds = MinSeconds, fadeSeconds = FadeSeconds;
        Phase phase = Phase.Loading;
        float t, phaseT, progress;
        bool built;

        /// Đã bấm "Bấm để tiếp tục" (đang mờ dần hoặc đã xong) – BeachGame bật game lên từ lúc này.
        public bool Continued => phase == Phase.Fade || phase == Phase.Done;

        /// Dùng LoadingScreen đặt sẵn trong scene (Systems/LoadingScreen) – không tạo object lúc chạy.
        public static LoadingScreen Create(Camera cam, Material unlit, LoadingView view)
        {
            var ls = FindAnyObjectByType<LoadingScreen>(FindObjectsInactive.Include);
            if (ls == null)
            {
                Debug.LogError("[BienDao] Thiếu LoadingScreen trong scene (Systems/LoadingScreen) – chạy menu BienDao/Đưa vào scene/Đặt IslandTravel + LoadingScreen vào scene. Bỏ qua màn loading.");
                BeachGame.MarkContinued();          // không có màn loading: coi như đã "bấm tiếp tục" (giống Abort)
                return null;
            }
            ls.gameObject.layer = Layer;
            ls.view = view;
            ls.Build(cam, unlit);
            return ls;
        }

        void Build(Camera camera, Material unlit)
        {
            cam = camera;
            if (view == null)
            {
                AssetLink.Missing("BeachGame → Loading View (LoadingCanvas trong scene)");
                Abort();
                return;
            }
            if (!view.Begin())
            {
                Debug.LogError("[BienDao] LoadingCanvas → ô Art (LoadingArt) trống hoặc thiếu khung hình / cá: kéo file LoadingArt đã nướng vào. Bỏ qua màn loading.");
                view.End();
                view = null;
                Abort();
                return;
            }
            minSeconds = view.minSeconds; fadeSeconds = view.fadeSeconds;
        }

        /// Không có gì để hiện: coi như đã "bấm tiếp tục" để BeachGame vào game ngay.
        void Abort()
        {
            phase = Phase.Done;
            Destroy(gameObject);
        }

        /// Tiến độ dựng đảo 0..1 (thanh tải).
        public void SetProgress(float p) { progress = Mathf.Clamp01(p); if (view != null) view.SetProgress(progress); }

        /// BeachGame dựng xong: đủ MinSeconds giây thì bắt đầu cảnh kéo cá.
        public void BuildFinished() { built = true; progress = 1f; if (view != null) view.SetProgress(1f); }

        void SetPhase(Phase p) { phase = p; phaseT = 0f; ShowRows(); }

        /// Mỗi bước chỉ hiện đúng các dòng chữ của bước đó (không bao giờ chồng nhau).
        void ShowRows()
        {
            if (view == null) return;
            view.ShowRows(phase == Phase.Loading, phase == Phase.Lift || phase == Phase.Tap || phase == Phase.Fade, phase == Phase.Tap || phase == Phase.Fade);
        }

        void Update()
        {
            if (cam == null || view == null) return;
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
    }
}
