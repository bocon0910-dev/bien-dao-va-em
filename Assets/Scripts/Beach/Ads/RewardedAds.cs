// Quảng cáo thật chỉ có khi: đã cài package LevelPlay (asmdef tự bật BIENDAO_LEVELPLAY) VÀ đang build Android/iOS.
// Editor đang để nền tảng Android → LevelPlay hiện màn quảng cáo thử (mock); để Windows → giả lập.
#if BIENDAO_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
#define REAL_ADS
#endif
using System;
using System.Collections;
using UnityEngine;
#if REAL_ADS
using Unity.Services.LevelPlay;
#endif

namespace Beach
{
    /// <summary>
    /// Quảng cáo có thưởng (xem hết 1 quảng cáo → nhận món đồ miễn phí). Nằm trên prefab Systems → RewardedAds.
    /// SDK: Unity LevelPlay (package com.unity.services.levelplay) – nền tảng quảng cáo Unity đang khuyên dùng
    /// (đấu giá giữa nhiều mạng quảng cáo, trong đó có Unity Ads).
    ///  - Android / iOS: quảng cáo THẬT (thêm máy vào "Test devices" trên LevelPlay để chỉ nhận quảng cáo thử).
    ///  - Editor (nền tảng Android/iOS): màn quảng cáo thử của LevelPlay.
    ///  - Windows / WebGL, chưa cài package hoặc chưa điền App Key: GIẢ LẬP.
    /// Nơi gọi: RewardedAds.Show("tên_vị_trí", ok => { if (ok) ...nhận thưởng... });
    ///
    /// Vòng đời:
    ///  Start → LevelPlay.Init(appKey) → (xong) tạo LevelPlayRewardedAd → LoadAd → (tải xong) sẵn sàng
    ///  Người chơi bấm → Show() → dừng game + tắt tiếng → ShowAd → OnAdRewarded (được thưởng) + OnAdClosed (đóng)
    ///  → bật lại game/tiếng → trả kết quả → LoadAd cái kế tiếp
    ///  Khởi động / tải lỗi → thử lại sau 2s, 4s, 8s… (mảng Retry Delays), thành công thì đếm lại từ đầu.
    /// Mọi thông số chỉnh ở Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class RewardedAds : MonoBehaviour
    {
        public static RewardedAds Instance { get; private set; }

        [Header("LevelPlay (Unity Dashboard → LevelPlay → Apps / Ad Units)")]
        [Tooltip("App Key của app Android trên LevelPlay (dãy chữ số, ví dụ 1a2b3c4d5).")]
        [SerializeField] string appKeyAndroid = "";
        [Tooltip("App Key của app iOS trên LevelPlay.")]
        [SerializeField] string appKeyIOS = "";
        [Tooltip("Ad Unit ID của quảng cáo có thưởng (Rewarded) – Android.")]
        [SerializeField] string rewardedAdUnitAndroid = "";
        [Tooltip("Ad Unit ID của quảng cáo có thưởng (Rewarded) – iOS.")]
        [SerializeField] string rewardedAdUnitIOS = "";
        [Tooltip("In log chi tiết của SDK + tự kiểm tra tích hợp (chỉ nên bật khi đang phát triển).")]
        [SerializeField] bool debugLogs = true;
        [Tooltip("Khi người chơi bấm mà quảng cáo chưa tải xong: chờ tối đa bao nhiêu giây (mạng chậm) rồi báo không có quảng cáo.")]
        [SerializeField] float loadTimeout = 8f;
        [Tooltip("Sau khi quảng cáo đóng, chờ thêm tối đa bao nhiêu giây cho tín hiệu 'được thưởng' (trên Android tín hiệu này có thể đến SAU khi đóng).")]
        [SerializeField] float rewardGrace = 1f;

        [Header("Tải lại khi lỗi (mất mạng, hết quảng cáo…)")]
        [Tooltip("Chờ bao nhiêu giây trước mỗi lần thử lại, lần lượt. Hết mảng thì giữ số cuối. Thành công thì đếm lại từ đầu. Để trống = không tự thử lại.")]
        [SerializeField] float[] retryDelays = { 2f, 4f, 8f, 16f, 32f, 60f };

        [Header("Trong lúc quảng cáo chạy")]
        [Tooltip("Tắt toàn bộ tiếng game (AudioListener.pause) để không chồng lên tiếng quảng cáo.")]
        [SerializeField] bool pauseAudio = true;
        [Tooltip("Dừng thời gian game (Time.timeScale = 0): cá, thuyền, đồng hồ ngày đêm đứng yên.")]
        [SerializeField] bool pauseTime = true;

        [Header("Giả lập (khi không có quảng cáo thật)")]
        [Tooltip("Bật = ở nền tảng không có quảng cáo (Windows, WebGL) hoặc chưa cài package / chưa điền App Key thì giả lập xem xong. Tắt = báo không có quảng cáo.")]
        [UnityEngine.Serialization.FormerlySerializedAs("simulate")]
        [SerializeField] bool simulateWhenUnavailable = true;
        [Tooltip("Số giây giả lập 'đang xem quảng cáo' (thời gian thật).")]
        [SerializeField] float simulateSeconds = 1.5f;

        bool busy;                          // đang xử lý 1 lượt xem (chặn bấm 2 lần)
        Action<bool> pending;               // lời gọi đang chờ quảng cáo xem xong
        bool paused;                        // game đang bị dừng vì quảng cáo
        float prevTimeScale = 1f;           // để trả lại đúng giá trị cũ
        bool prevAudioPause;
#if REAL_ADS
        bool useRealAds;                    // đã điền App Key + Ad Unit → dùng LevelPlay, KHÔNG giả lập
        bool initialized;
        bool loading;                       // đang tải (tránh gọi LoadAd chồng)
        bool showing;                       // quảng cáo đang hiện
        bool rewarded;                      // lượt xem này đã nhận tín hiệu "được thưởng"
        int retryAttempt;                   // số lần thử lại liên tiếp (chọn phần tử trong retryDelays)
        Coroutine retryRoutine;
        LevelPlayRewardedAd ad;
#endif

        void OnEnable() { Instance = this; }
        void OnDisable()
        {
            if (Instance == this) Instance = null;
            ResumeGame();                   // không bao giờ để game kẹt ở trạng thái dừng
            busy = false;
        }

        /// Đang chờ một quảng cáo (chặn bấm 2 lần).
        public static bool Busy => Instance != null && Instance.busy;

        // =====================================================================
        //  Khởi động (một lần khi vào game)
        // =====================================================================
        void Start()
        {
#if REAL_ADS
            if (string.IsNullOrEmpty(AppKey) || string.IsNullOrEmpty(AdUnitId))
            {
                Debug.LogWarning("[Ads] Chưa điền App Key / Rewarded Ad Unit (Systems → RewardedAds) – dùng giả lập.");
                return;
            }
            useRealAds = true;
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            if (debugLogs) LevelPlay.SetAdaptersDebug(true);
            Init();
#endif
        }

        void OnDestroy()
        {
#if REAL_ADS
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            if (ad != null) { ad.DestroyAd(); ad = null; }
#endif
        }

        // =====================================================================
        //  API cho game gọi
        // =====================================================================
        /// Xem một quảng cáo có thưởng. done(true) = xem hết, được thưởng; done(false) = lỗi / không có quảng cáo / bỏ giữa chừng.
        public static void Show(string placement, Action<bool> done)
        {
            if (Instance == null)
            {
                AssetLink.Missing("Systems → RewardedAds (prefab Systems chưa có thành phần RewardedAds – chạy menu BienDao/Quảng cáo/Thêm RewardedAds vào Systems)");
                done?.Invoke(false);
                return;
            }
            if (Instance.busy) { done?.Invoke(false); return; }
            Instance.StartCoroutine(Instance.Run(placement, done));
        }

        IEnumerator Run(string placement, Action<bool> done)
        {
            busy = true;
            placementNow = placement;
            GameAnalytics.Event(GameAnalytics.Events.AdRequest, "placement", placement);
#if REAL_ADS
            if (useRealAds)
            {
                // chưa sẵn sàng → thử ngay (huỷ lượt chờ thử lại) và đợi tối đa loadTimeout giây
                if (!initialized) Init();
                else Load();
                float t = 0f;
                while (!Ready && t < loadTimeout) { t += Time.unscaledDeltaTime; yield return null; }
                if (!Ready)
                {
                    Debug.LogWarning("[Ads] Chưa có quảng cáo (mạng / hết quảng cáo) tại \"" + placement + "\" → không thưởng.");
                    Finish(false, done, "no_fill");
                    yield break;
                }
                pending = done;
                rewarded = false;
                showing = true;
                Debug.Log("[Ads] Hiện quảng cáo tại \"" + placement + "\".");
                // Màn quảng cáo thử của LevelPlay trong Editor đếm ngược bằng WaitForSeconds (thời gian game)
                // → nếu timeScale = 0 nó đứng mãi. Nên trong Editor chỉ tắt tiếng, không dừng thời gian.
                // Trên điện thoại quảng cáo chạy ngoài Unity nên dừng thời gian bình thường.
                PauseGame(!Application.isEditor);
                ad.ShowAd();    // không truyền placement: LevelPlay chỉ nhận tên placement đã tạo trên dashboard
                yield break;    // kết quả về OnAdRewarded / OnAdClosed / OnAdDisplayFailed
            }
#endif
            if (!simulateWhenUnavailable)
            {
                Debug.LogWarning("[Ads] Không có quảng cáo ở nền tảng này và giả lập đang tắt.");
                Finish(false, done, "unavailable");
                yield break;
            }
            PauseGame();
            yield return new WaitForSecondsRealtime(simulateSeconds);   // thời gian thật: không bị timeScale = 0 làm đứng
            Debug.Log("[Ads] (giả lập) xem xong quảng cáo tại \"" + placement + "\" → trả thưởng.");
            Finish(true, done, "simulated");
        }

        /// Kết thúc 1 lượt xem: bật lại game TRƯỚC, rồi mới trả kết quả (để phần thưởng/âm thanh nhận thưởng chạy bình thường).
        string placementNow = "";         // vị trí của lượt xem đang chạy (gửi kèm sự kiện theo dõi)

        void Finish(bool ok, Action<bool> done, string reason)
        {
            // theo dõi người chơi: được thưởng hay không, vì sao (no_fill / skipped / show_failed / unavailable)
            if (ok) GameAnalytics.Event(GameAnalytics.Events.AdReward, "placement", placementNow, "source", reason);
            else GameAnalytics.Event(GameAnalytics.Events.AdNoReward, "placement", placementNow, "reason", reason);
            ResumeGame();
            busy = false;
            pending = null;
            done?.Invoke(ok);
        }

        // =====================================================================
        //  Dừng / chạy lại game quanh quảng cáo
        // =====================================================================
        bool timePaused;                    // lần dừng này có dừng thời gian không (để trả lại đúng)

        void PauseGame(bool allowTimePause = true)
        {
            if (paused) return;
            paused = true;
            prevTimeScale = Time.timeScale;
            prevAudioPause = AudioListener.pause;
            timePaused = pauseTime && allowTimePause;
            if (timePaused) Time.timeScale = 0f;
            if (pauseAudio) AudioListener.pause = true;
        }

        void ResumeGame()
        {
            if (!paused) return;
            paused = false;
            if (timePaused) Time.timeScale = prevTimeScale;
            if (pauseAudio) AudioListener.pause = prevAudioPause;
        }

#if REAL_ADS
        // =====================================================================
        //  LevelPlay: khởi động / tải / thử lại
        // =====================================================================
        string AppKey => Application.platform == RuntimePlatform.IPhonePlayer ? appKeyIOS : appKeyAndroid;
        string AdUnitId => Application.platform == RuntimePlatform.IPhonePlayer ? rewardedAdUnitIOS : rewardedAdUnitAndroid;
        bool Ready => initialized && ad != null && ad.IsAdReady();

        void Init()
        {
            CancelRetry();
            LevelPlay.Init(AppKey);         // kết quả về OnInitSuccess / OnInitFailed
        }

        void Load()
        {
            if (ad == null || loading || showing || ad.IsAdReady()) return;
            CancelRetry();
            loading = true;
            ad.LoadAd();
        }

        /// Hẹn thử lại sau retryDelays[lần thử] giây (giữ số cuối khi hết mảng). Mảng trống = không thử lại.
        void ScheduleRetry(Action action, string what)
        {
            if (retryDelays == null || retryDelays.Length == 0) return;
            float delay = retryDelays[Mathf.Min(retryAttempt, retryDelays.Length - 1)];
            retryAttempt++;
            Debug.Log("[Ads] Thử " + what + " lại sau " + delay + "s (lần " + retryAttempt + ").");
            CancelRetry();
            retryRoutine = StartCoroutine(RetryAfter(delay, action));
        }

        IEnumerator RetryAfter(float delay, Action action)
        {
            yield return new WaitForSecondsRealtime(delay);
            retryRoutine = null;
            action();
        }

        void CancelRetry()
        {
            if (retryRoutine == null) return;
            StopCoroutine(retryRoutine);
            retryRoutine = null;
        }

        // ---- khởi động ----
        void OnInitSuccess(LevelPlayConfiguration config)
        {
            if (initialized) return;
            initialized = true;
            retryAttempt = 0;
            Debug.Log("[Ads] LevelPlay sẵn sàng.");
            if (debugLogs) LevelPlay.ValidateIntegration();     // in danh sách mạng quảng cáo đã tích hợp đúng/sai

            ad = new LevelPlayRewardedAd(AdUnitId);
            ad.OnAdLoaded += OnAdLoaded;
            ad.OnAdLoadFailed += OnAdLoadFailed;
            ad.OnAdRewarded += OnAdRewarded;
            ad.OnAdClosed += OnAdClosed;
            ad.OnAdDisplayFailed += OnAdDisplayFailed;
            ad.OnAdImpressionDataReady += OnImpression;
            Load();
        }
        void OnInitFailed(LevelPlayInitError error)
        {
            Debug.LogWarning("[Ads] Khởi động LevelPlay lỗi: " + error.ErrorCode + " – " + error.ErrorMessage);
            ScheduleRetry(Init, "khởi động");
        }

        // ---- tải ----
        void OnAdLoaded(LevelPlayAdInfo info)
        {
            loading = false;
            retryAttempt = 0;
        }
        void OnAdLoadFailed(LevelPlayAdError error)
        {
            loading = false;
            Debug.LogWarning("[Ads] Tải quảng cáo lỗi: " + error.ErrorCode + " – " + error.ErrorMessage);
            ScheduleRetry(Load, "tải quảng cáo");
        }

        // ---- hiện ----
        void OnAdRewarded(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            rewarded = true;                // có thể đến trước HOẶC sau OnAdClosed
        }
        void OnAdClosed(LevelPlayAdInfo info)
        {
            showing = false;
            StartCoroutine(FinishAfterClose());
        }
        IEnumerator FinishAfterClose()
        {
            float t = 0f;
            while (!rewarded && t < rewardGrace) { t += Time.unscaledDeltaTime; yield return null; }
            Debug.Log("[Ads] Quảng cáo đóng" + (rewarded ? " → trả thưởng." : " (chưa xem hết) → không thưởng."));
            Finish(rewarded, pending, rewarded ? "levelplay" : "skipped");
            Load();                         // tải sẵn quảng cáo kế tiếp
        }
        void OnAdDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            showing = false;
            Debug.LogWarning("[Ads] Hiện quảng cáo lỗi: " + error.ErrorCode + " – " + error.ErrorMessage);
            Finish(false, pending, "show_failed");
            Load();
        }

        // ---- doanh thu: gửi sự kiện CHUẨN ad_impression của GA4 (Firebase tự cộng vào báo cáo doanh thu quảng cáo) ----
        void OnImpression(LevelPlayImpressionData d)
        {
            GameAnalytics.Event(GameAnalytics.Events.AdImpression,
                "ad_platform", "LevelPlay", "ad_source", d.AdNetwork, "ad_format", d.AdFormat,
                "ad_unit_name", d.MediationAdUnitName, "currency", "USD", "value", d.Revenue ?? 0.0);
        }
#endif
    }
}
