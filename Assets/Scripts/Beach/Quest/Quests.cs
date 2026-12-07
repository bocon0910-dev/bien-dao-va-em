using System;
using UnityEngine;
using Beach.UI;

namespace Beach
{
    public enum QuestKind { Welcome, Catch, Sell, RodUpgrade, CatchOnBoat, OwnBoat, Harpoon, Hunt, UnlockIce }

    public class QuestDef
    {
        public QuestKind Kind;
        public string Title;
        public QuestIcon Icon;
        public int Need = 1;        // số lần cần (câu 5 con, nâng 5 lần…)
        public int Arg;             // OwnBoat: loại thuyền
        public int Reward;          // xu thưởng khi xong
    }

    /// <summary>
    /// Chuỗi nhiệm vụ (kiêm hướng dẫn chơi), làm lần lượt từng cái:
    ///  chào mừng (thuyền trưởng) → câu 5 cá → bán cá → nâng cần 5 lần → câu 5 cá trên thuyền → mua thuyền máy
    ///  → mua lao móc → săn 3 cá mập → mua tàu cá lớn → mở Đảo Băng.
    /// Nhiệm vụ kiểu "có thứ gì" (thuyền, lao, đảo, cấp cần) tự xong nếu đã có sẵn (bản lưu cũ);
    /// nhiệm vụ đếm (câu, bán, săn) đếm từ lúc nhận. Xong là tự nhận thưởng, nhiệm vụ mới hiện ngay.
    /// Lưu riêng (PlayerPrefs "BienDao.Quest.v1"); F9 xoá cả file lưu game lẫn nhiệm vụ.
    /// </summary>
    public static class Quests
    {
        /// THỨ TỰ quan trọng: file lưu dùng chỉ số → chỉ thêm nhiệm vụ mới vào CUỐI.
        public static readonly QuestDef[] All =
        {
            new QuestDef { Kind = QuestKind.Welcome,     Title = "Gặp thuyền trưởng",  Icon = QuestIcon.Check },
            new QuestDef { Kind = QuestKind.Catch,       Title = "Câu 5 con cá",       Icon = QuestIcon.Fish,      Need = 5,  Reward = 50 },
            new QuestDef { Kind = QuestKind.Sell,        Title = "Bán cá",             Icon = QuestIcon.Coin,      Reward = 50 },
            new QuestDef { Kind = QuestKind.RodUpgrade,  Title = "Mua cần thường",     Icon = QuestIcon.Rod,       Need = 1,  Reward = 600 },
            new QuestDef { Kind = QuestKind.CatchOnBoat, Title = "Câu 5 con cá",       Icon = QuestIcon.Boat,      Need = 5,  Reward = 300 },
            new QuestDef { Kind = QuestKind.OwnBoat,     Title = "Mua thuyền máy",     Icon = QuestIcon.Motorboat, Arg = 1,   Reward = 1000 },
            new QuestDef { Kind = QuestKind.Harpoon,     Title = "Mua lao móc",        Icon = QuestIcon.Harpoon,   Reward = 500 },
            new QuestDef { Kind = QuestKind.Hunt,        Title = "Săn cá mập",         Icon = QuestIcon.Shark,     Need = 3,  Reward = 2000 },
            new QuestDef { Kind = QuestKind.OwnBoat,     Title = "Mua tàu cá lớn",     Icon = QuestIcon.Trawler,   Arg = 2,   Reward = 5000 },
            new QuestDef { Kind = QuestKind.UnlockIce,   Title = "Mở Đảo Băng",        Icon = QuestIcon.Island,    Reward = 10000 },
        };

        /// Nhiệm vụ đang làm (All.Length = đã xong hết).
        public static int Index { get; private set; }
        /// Đếm của nhiệm vụ đang làm (câu / bán / săn được bao nhiêu kể từ lúc nhận).
        public static int Count { get; private set; }
        public static QuestDef Current => Index < All.Length ? All[Index] : null;
        public static bool AllDone => Index >= All.Length;
        /// Tăng mỗi khi có gì đổi → thẻ nhiệm vụ vẽ lại.
        public static int Version { get; private set; }
        /// Đã nói lời kết (xong hết nhiệm vụ).
        public static bool FarewellSaid { get; private set; }

        /// Gọi khi một nhiệm vụ xong (thẻ nhiệm vụ hiện "Hoàn thành!" + thưởng).
        public static event Action<QuestDef> Completed;

        public static bool Is(QuestKind k) => Current != null && Current.Kind == k;

        /// Hướng dẫn con cá đầu tiên: cá nhỏ, kéo yếu và chậm.
        public static bool FirstFishTutorial => Is(QuestKind.Catch) && Count == 0 && GameSettings.Tutorial;

        // ---------------- tiến độ ----------------
        /// Tiến độ hiện tại / cần đạt của nhiệm vụ đang làm.
        public static int Have
        {
            get
            {
                var q = Current;
                if (q == null) return 0;
                switch (q.Kind)
                {
                    case QuestKind.RodUpgrade:
                        return Progress.RodsOwned > 1 ? 1 : 0;          // đã mua thêm ít nhất một cần
                    case QuestKind.OwnBoat: return Progress.OwnsBoat(q.Arg) ? 1 : 0;
                    case QuestKind.Harpoon: return Progress.HasHarpoon ? 1 : 0;
                    case QuestKind.UnlockIce: return Progress.IceUnlocked ? 1 : 0;
                    default: return Mathf.Min(q.Need, Count);
                }
            }
        }

        /// Giá phải trả cho nhiệm vụ mua (0 nếu không phải nhiệm vụ mua).
        public static int Cost
        {
            get
            {
                var q = Current;
                if (q == null) return 0;
                switch (q.Kind)
                {
                    case QuestKind.OwnBoat: return BoatTypes.All[q.Arg].Price;
                    case QuestKind.Harpoon: return Progress.HarpoonPrice;
                    case QuestKind.RodUpgrade: return Progress.Rods[1].Price;
                    case QuestKind.UnlockIce: return Progress.IceUnlockPrice;
                    default: return 0;
                }
            }
        }

        // ---------------- sự kiện từ game ----------------
        public static void OnCatch(bool onBoat)
        {
            if (Is(QuestKind.Catch) || (Is(QuestKind.CatchOnBoat) && onBoat)) Bump();
        }

        public static void OnSell(int fish)
        {
            if (fish > 0 && Is(QuestKind.Sell)) Bump();
        }

        public static void OnHunt()
        {
            if (Is(QuestKind.Hunt)) Bump();
        }

        /// Lời chào của thuyền trưởng đã xong → nhận nhiệm vụ đầu.
        public static void WelcomeDone()
        {
            if (Is(QuestKind.Welcome)) Complete();
        }

        public static void SayFarewell()
        {
            FarewellSaid = true;
            Save();
        }

        static void Bump()
        {
            Count++;
            Version++;
            Save();
            Check();
        }

        /// Kiểm tra nhiệm vụ đang làm đã đạt chưa (gọi mỗi khung) – kiểu "có thứ gì" tự xong luôn.
        public static void Check()
        {
            for (int guard = 0; guard < All.Length; guard++)
            {
                var q = Current;
                if (q == null || q.Kind == QuestKind.Welcome) return;
                if (Have < q.Need) return;
                Complete();
            }
        }

        static void Complete()
        {
            var q = Current;
            if (q == null) return;
            Index++;
            Count = 0;
            Version++;
            if (q.Reward > 0) Progress.AddMoney(q.Reward);       // tự lưu Progress
            Save();
            Completed?.Invoke(q);
        }

        // ---------------- lưu / tải ----------------
        const string Key = "BienDao.Quest.v1";

        [Serializable] class SaveData { public int index, count; public bool farewell; }

        public static void Save()
        {
            var d = new SaveData { index = Index, count = Count, farewell = FarewellSaid };
            SaveStore.SetString(Key, JsonUtility.ToJson(d));
            SaveStore.Flush();
        }

        public static void Load()
        {
            Index = 0; Count = 0; FarewellSaid = false;
            try
            {
                string json = SaveStore.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var d = JsonUtility.FromJson<SaveData>(json);
                    Index = Mathf.Clamp(d.index, 0, All.Length);
                    Count = Mathf.Max(0, d.count);
                    FarewellSaid = d.farewell;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Beach] Không đọc được nhiệm vụ, làm lại từ đầu: " + e.Message);
            }
            Version++;
        }

        public static void ResetAll()
        {
            SaveStore.DeleteKey(Key);
            Load();
        }
    }
}
