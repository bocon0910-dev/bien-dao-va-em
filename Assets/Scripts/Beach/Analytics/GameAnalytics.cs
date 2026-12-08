// Gửi dữ liệu thật chỉ khi: đã cài package Firebase Analytics (asmdef tự bật BIENDAO_FIREBASE) VÀ đang build Android/iOS.
// Windows / WebGL / Editor: chỉ in ra Console (nếu bật Log To Console) – game vẫn chạy bình thường.
#if BIENDAO_FIREBASE && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
#define REAL_GA
#endif
using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if REAL_GA
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

namespace Beach
{
    /// <summary>
    /// Theo dõi người chơi sau khi ra mắt – Google Analytics 4 qua Firebase Analytics. Nằm trên prefab Systems → GameAnalytics.
    ///
    /// KỊCH BẢN THEO DÕI (4 nhóm):
    ///  1. Hướng dẫn (chuỗi nhiệm vụ):  quest_complete (step, quest) mỗi nhiệm vụ xong; tutorial_complete khi xong NHIỆM VỤ ĐÍCH
    ///     (ô Tutorial Goal, mặc định "Săn cá mập"). User property quest_step = đang ở bước mấy → người bỏ dở dừng ở đâu.
    ///  2. Lối chơi: Firebase tự đo thời lượng phiên + retention. Game gửi play_time (giây trên bờ / trên thuyền / câu cá / săn cá mập)
    ///     mỗi Flush Every giây và khi thoát / ẩn app; fish_lost (loài, độ hiếm, cần đang dùng, lý do) mỗi lần câu hụt.
    ///  3. Kinh tế: earn_virtual_currency khi bán cá (xu, số cá, giá TB); spend_virtual_currency khi mua cần / thuyền bằng xu,
    ///     kèm số cá đã câu + đã bán, xu kiếm được, giá TB mỗi con KỂ TỪ LẦN MUA TRƯỚC.
    ///  4. Quảng cáo: ad_request → ad_impression → ad_reward / ad_no_reward (lý do skipped / no_fill…) theo placement (vật phẩm).
    ///
    /// Nơi gọi: một dòng ở đúng chỗ sự việc xảy ra (GameAnalytics.OnSell(...), GameAnalytics.Event(...)).
    /// Sự kiện gọi trước khi Firebase khởi động xong được giữ trong hàng đợi rồi gửi bù.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameAnalytics : MonoBehaviour
    {
        // ---- tên sự kiện (theo quy ước GA4: chữ thường, gạch dưới, tối đa 40 ký tự) ----
        public static class Events
        {
            public const string GameStart = "game_start";                     // vào game (island)
            // 1. hướng dẫn
            public const string QuestComplete = "quest_complete";             // xong 1 nhiệm vụ (step, quest)
            public const string TutorialComplete = "tutorial_complete";       // sự kiện CHUẨN của GA4: xong nhiệm vụ đích
            // 2. lối chơi
            public const string PlayTime = "play_time";                       // giây trên bờ / thuyền / câu / săn (shore_sec, boat_sec, fishing_sec, shark_sec, total_sec)
            public const string FishCaught = "fish_caught";                   // câu được cá (species, rarity, rod)
            public const string FishLost = "fish_lost";                       // câu hụt (species, rarity, rod, reason)
            // 3. kinh tế
            public const string EarnCurrency = "earn_virtual_currency";       // sự kiện CHUẨN của GA4: bán cá (value, fish_count, avg_price)
            public const string SpendCurrency = "spend_virtual_currency";     // sự kiện CHUẨN của GA4: mua cần / thuyền (item_name, value, fish_*_since…)
            // 4. quảng cáo
            public const string AdRequest = "ad_request";                     // bấm xem quảng cáo (placement)
            public const string AdReward = "ad_reward";                       // xem hết → được thưởng (placement)
            public const string AdNoReward = "ad_no_reward";                  // bỏ giữa chừng / lỗi / không có quảng cáo (placement, reason)
            public const string AdImpression = "ad_impression";               // sự kiện CHUẨN của GA4: doanh thu quảng cáo (LevelPlay gửi)
        }

        public static GameAnalytics Instance { get; private set; }

        [Tooltip("Tắt = không gửi gì (ví dụ người chơi từ chối theo dõi).")]
        [SerializeField] bool collectionEnabled = true;
        [Tooltip("In mỗi sự kiện ra Console – để kiểm tra trong Editor / bản Windows (nơi Firebase không gửi được).")]
        [SerializeField] bool logToConsole = true;
#pragma warning disable 0414   // chỉ dùng trong bản Android/iOS có Firebase → Editor báo "không dùng" là bình thường
        [Tooltip("Giữ tối đa bao nhiêu sự kiện chờ Firebase khởi động xong (chỉ có tác dụng trên bản Android).")]
        [SerializeField] int maxQueued = 50;
#pragma warning restore 0414

        [Header("1. Hướng dẫn")]
        [Tooltip("Nhiệm vụ ĐÍCH của phần hướng dẫn: xong nhiệm vụ này → gửi tutorial_complete. Kéo file trong Assets/Data/Quests vào (mặc định SanCaMap).")]
        [SerializeField] QuestDef tutorialGoal;

        [Header("2. Thời gian chơi")]
        [Tooltip("Cứ bao nhiêu giây gửi play_time một lần (ngoài lúc thoát / ẩn app) – để mất app đột ngột cũng không mất hết số liệu.")]
        [SerializeField] float flushEvery = 120f;

        struct Pending { public string name; public object[] kv; }
        readonly List<Pending> queue = new List<Pending>();
        bool ready;

        // thời gian chơi chưa gửi (giây)
        float shoreT, boatT, fishingT, sharkT, sinceFlush;

        void OnEnable()
        {
            Instance = this;
            Quests.Completed += OnQuestCompleted;
            LoadCounters();
        }

        void OnDisable()
        {
            FlushPlayTime();                     // chuyển đảo (Systems nạp lại) / thoát: gửi nốt phần thời gian còn lại
            Quests.Completed -= OnQuestCompleted;
            if (Instance == this) Instance = null;
        }

        static bool sessionLogged;          // game_start chỉ 1 lần mỗi lần mở app (Systems nạp lại khi chuyển đảo)

        void Start()
        {
            if (!sessionLogged) { sessionLogged = true; Event(Events.GameStart, "island", Islands.Current.ToString()); }
            SetUserProperty("quest_step", Quests.Index.ToString());
#if REAL_GA
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning("[GA] Firebase không dùng được: " + task.Result + " → không gửi dữ liệu.");
                    return;
                }
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(collectionEnabled);
                ready = true;
                Debug.Log("[GA] Firebase Analytics sẵn sàng, gửi bù " + queue.Count + " sự kiện.");
                foreach (var kv in pendingProps) FirebaseAnalytics.SetUserProperty(kv.Key, kv.Value);
                pendingProps.Clear();
                foreach (var p in queue) Send(p.name, p.kv);
                queue.Clear();
            });
#endif
        }

        // =====================================================================
        //  2. Thời gian chơi: cộng dồn mỗi khung, gửi theo đợt
        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 1f) return;     // khung hình giật (vừa quay lại app) không tính
            bool inBoat = Boat.Instance != null && Boat.Instance.InBoat;
            if (inBoat) boatT += dt; else shoreT += dt;
            if (Fishing.FishingController.Busy) fishingT += dt;
            if (Sharks.Engaged) sharkT += dt;
            sinceFlush += dt;
            if (flushEvery > 0f && sinceFlush >= flushEvery) FlushPlayTime();
        }

        void OnApplicationPause(bool paused) { if (paused) FlushPlayTime(); }
        void OnApplicationQuit() => FlushPlayTime();

        /// Gửi phần thời gian đã cộng dồn (số giây nguyên; phần lẻ giữ lại cho lần sau). GA4 cộng các đợt lại = tổng thời gian.
        void FlushPlayTime()
        {
            sinceFlush = 0f;
            int shore = Take(ref shoreT), boat = Take(ref boatT), fishing = Take(ref fishingT), shark = Take(ref sharkT);
            if (shore + boat == 0) return;
            Event(Events.PlayTime, "shore_sec", shore, "boat_sec", boat, "fishing_sec", fishing, "shark_sec", shark,
                  "total_sec", shore + boat, "island", Islands.Current.ToString());
        }

        static int Take(ref float t) { int s = Mathf.FloorToInt(t); t -= s; return s; }

        // =====================================================================
        //  1. Hướng dẫn: mỗi nhiệm vụ xong
        // =====================================================================
        void OnQuestCompleted(QuestDef q)
        {
            int step = Quests.Index;             // đã cộng: nhiệm vụ thứ mấy vừa xong (1 = nhiệm vụ đầu)
            Event(Events.QuestComplete, "step", step, "quest", q.key);
            SetUserProperty("quest_step", step.ToString());
            if (tutorialGoal != null && q == tutorialGoal) Event(Events.TutorialComplete, "step", step, "quest", q.key);
        }

        // =====================================================================
        //  Lối chơi + kinh tế: nơi gọi trong game
        // =====================================================================
        /// Câu được cá (FishingController).
        public static void OnFishCaught(string species, string rarity)
        {
            var a = Instance; if (a == null) return;
            a.counters.caught++; a.SaveCounters(false);
            Event(Events.FishCaught, "species", species, "rarity", rarity, "rod", Progress.Rod.Name);
        }

        /// Câu hụt (FishingController): reason = escape (cá sổng) / line_break (đứt dây).
        public static void OnFishLost(string species, string rarity, string reason)
        {
            Event(Events.FishLost, "species", species, "rarity", rarity, "rod", Progress.Rod.Name, "reason", reason);
        }

        /// Bán cá (ShopUI): coins = tổng xu nhận, fish = số con.
        public static void OnSell(int coins, int fish)
        {
            var a = Instance; if (a == null || fish <= 0) return;
            a.counters.sold += fish; a.counters.earned += coins; a.SaveCounters(true);
            Event(Events.EarnCurrency, "virtual_currency_name", "xu", "value", coins, "fish_count", fish, "avg_price", coins / fish);
        }

        /// Mua bằng xu (Progress): kind = rod / boat. Gửi kèm số liệu KỂ TỪ LẦN MUA TRƯỚC rồi đếm lại từ 0.
        public static void OnPurchase(string kind, string item, int price)
        {
            var a = Instance; if (a == null) return;
            var c = a.counters;
            Event(Events.SpendCurrency, "virtual_currency_name", "xu", "value", price, "item_name", item, "item_type", kind,
                  "fish_caught_since", c.caught, "fish_sold_since", c.sold, "coins_earned_since", c.earned,
                  "avg_fish_price", c.sold > 0 ? c.earned / c.sold : 0);
            a.counters = new Counters();
            a.SaveCounters(true);
        }

        // ---- bộ đếm "kể từ lần mua trước" – lưu cùng chỗ với file lưu game (SaveStore), qua được nhiều lần chơi ----
        [System.Serializable] class Counters { public int caught, sold, earned; }
        Counters counters = new Counters();
        const string CountersKey = "BienDao.Analytics.v1";

        void LoadCounters()
        {
            try
            {
                string json = SaveStore.GetString(CountersKey, "");
                counters = string.IsNullOrEmpty(json) ? new Counters() : JsonUtility.FromJson<Counters>(json) ?? new Counters();
            }
            catch { counters = new Counters(); }
        }

        void SaveCounters(bool flush)
        {
            SaveStore.SetString(CountersKey, JsonUtility.ToJson(counters));
            if (flush) SaveStore.Flush();
        }

        // =====================================================================
        //  Gửi
        // =====================================================================
        /// Ghi một sự kiện. kv = các cặp tên tham số, giá trị. Không có GameAnalytics trong scene → bỏ qua (không làm hỏng game).
        public static void Event(string name, params object[] kv)
        {
            var a = Instance;
            if (a == null || !a.collectionEnabled) return;
            if (a.logToConsole) Debug.Log("[GA] " + name + Describe(kv));
#if REAL_GA
            if (!a.ready)
            {
                if (a.queue.Count < a.maxQueued) a.queue.Add(new Pending { name = name, kv = kv });
                return;
            }
            Send(name, kv);
#endif
        }

#if REAL_GA
        readonly Dictionary<string, string> pendingProps = new Dictionary<string, string>();
#endif
        /// Thuộc tính người chơi (GA4 user property) – lọc / chia nhóm người chơi trong báo cáo (ví dụ quest_step = bỏ dở ở bước mấy).
        public static void SetUserProperty(string name, string value)
        {
            var a = Instance;
            if (a == null || !a.collectionEnabled) return;
            if (a.logToConsole) Debug.Log("[GA] user property " + name + " = " + value);
#if REAL_GA
            if (a.ready) FirebaseAnalytics.SetUserProperty(name, value);
            else a.pendingProps[name] = value;
#endif
        }

        static string Describe(object[] kv)
        {
            if (kv == null || kv.Length == 0) return "";
            var sb = new StringBuilder(" {");
            for (int i = 0; i + 1 < kv.Length; i += 2) sb.Append(i == 0 ? "" : ", ").Append(kv[i]).Append('=').Append(kv[i + 1]);
            return sb.Append('}').ToString();
        }

#if REAL_GA
        static void Send(string name, object[] kv)
        {
            if (kv == null || kv.Length < 2) { FirebaseAnalytics.LogEvent(name); return; }
            var ps = new Parameter[kv.Length / 2];
            for (int i = 0; i < ps.Length; i++)
            {
                string k = kv[i * 2] as string;
                object v = kv[i * 2 + 1];
                switch (v)
                {
                    case int n: ps[i] = new Parameter(k, n); break;
                    case long n: ps[i] = new Parameter(k, n); break;
                    case float f: ps[i] = new Parameter(k, (double)f); break;
                    case double d: ps[i] = new Parameter(k, d); break;
                    case bool b: ps[i] = new Parameter(k, b ? 1L : 0L); break;
                    default: ps[i] = new Parameter(k, v != null ? v.ToString() : ""); break;
                }
            }
            FirebaseAnalytics.LogEvent(name, ps);
        }
#endif
    }
}
