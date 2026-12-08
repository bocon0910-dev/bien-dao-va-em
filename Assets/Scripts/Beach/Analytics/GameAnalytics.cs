// Gửi dữ liệu thật chỉ khi: đã cài package Firebase Analytics (asmdef tự bật BIENDAO_FIREBASE) VÀ đang build Android/iOS.
// Windows / WebGL / chưa cài: chỉ in ra Console (nếu bật Log To Console) – game vẫn chạy bình thường.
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
    /// Nơi gọi (một dòng, ở đúng chỗ sự việc xảy ra):
    ///   GameAnalytics.Event("fish_caught", "species", "ca_thu", "kg", 2.4f);
    /// Tham số truyền theo cặp tên, giá trị (string / int / float / bool).
    /// Firebase tự đo: số người chơi, phiên chơi, thời gian chơi, thiết bị, quốc gia, giữ chân (retention).
    /// Game gửi thêm sự kiện riêng: xem danh sách ở Events (dưới).
    /// Sự kiện gọi trước khi Firebase khởi động xong được giữ trong hàng đợi rồi gửi bù.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameAnalytics : MonoBehaviour
    {
        // ---- tên sự kiện (theo quy ước GA4: chữ thường, gạch dưới, tối đa 40 ký tự) ----
        public static class Events
        {
            public const string GameStart = "game_start";                     // vào game (island)
            public const string FishCaught = "fish_caught";                   // câu được cá (species, rarity, kg, cm, island, in_boat)
            public const string FishLost = "fish_lost";                       // sổng cá / đứt dây (species, rarity, reason)
            public const string EarnCurrency = "earn_virtual_currency";       // sự kiện CHUẨN của GA4: bán cá (virtual_currency_name, value, fish_count)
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

        struct Pending { public string name; public object[] kv; }
        readonly List<Pending> queue = new List<Pending>();
        bool ready;

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        static bool sessionLogged;          // game_start chỉ 1 lần mỗi lần mở app (Systems nạp lại khi chuyển đảo)

        void Start()
        {
            if (!sessionLogged) { sessionLogged = true; Event(Events.GameStart, "island", Islands.Current.ToString()); }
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
                foreach (var p in queue) Send(p.name, p.kv);
                queue.Clear();
            });
#endif
        }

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
